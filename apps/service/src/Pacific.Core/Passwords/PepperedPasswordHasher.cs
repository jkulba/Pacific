using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Pacific.Core.Passwords;

/// <summary>
/// Turns a password into the value to store, and verifies it. The value is a
/// <see cref="PasswordHasher{TUser}"/> hash, which carries its own salt and cost, encrypted with
/// AES-GCM under a pepper key and laid out as nonce, ciphertext, tag.
/// </summary>
public sealed class PepperedPasswordHasher(PepperKeys keys)
{
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private const int IterationCount = 220_000;

    private readonly PasswordHasher<object> _hasher =
        new(Options.Create(new PasswordHasherOptions { IterationCount = IterationCount }));

    // A value that no password is checked against for real. Made on first use.
    private HashedPassword? _decoy;

    /// <summary>Does the work of <see cref="Verify"/> when there is no stored value to check.</summary>
    public void VerifyNothing(string password) => Verify(_decoy ??= Hash("no user has this password"), password);

    /// <summary>Does not apply <see cref="PasswordRules"/>, which are for new passwords only.</summary>
    public HashedPassword Hash(string password)
    {
        if (!PasswordText.TryNormalize(password, out var normalized))
        {
            throw new ArgumentException("The password is not valid Unicode.", nameof(password));
        }

        // The default hasher never reads the user it is given.
        var hash = Convert.FromBase64String(_hasher.HashPassword(this, normalized));

        var stored = new byte[NonceSize + hash.Length + TagSize];
        var nonce = stored.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(keys.Current, TagSize);
        aes.Encrypt(nonce, hash, stored.AsSpan(NonceSize, hash.Length), stored.AsSpan(NonceSize + hash.Length));
        return new HashedPassword(stored, keys.CurrentKeyId);
    }

    /// <summary>
    /// <see cref="PasswordVerificationResult.SuccessRehashNeeded"/> means the password is right but
    /// should be hashed again, because it was stored with an older key or a lower cost. A value that
    /// cannot be read, because its key is not configured or it has been altered, fails in the same
    /// way as a wrong password.
    /// </summary>
    public PasswordVerificationResult Verify(HashedPassword stored, string password)
    {
        if (!PasswordText.TryNormalize(password, out var normalized) || !TryDecrypt(stored, out var hash))
        {
            return PasswordVerificationResult.Failed;
        }

        var result = _hasher.VerifyHashedPassword(this, Convert.ToBase64String(hash), normalized);
        var oldKey = !string.Equals(stored.PepperKeyId, keys.CurrentKeyId, StringComparison.OrdinalIgnoreCase);
        return result == PasswordVerificationResult.Success && oldKey
            ? PasswordVerificationResult.SuccessRehashNeeded
            : result;
    }

    private bool TryDecrypt(HashedPassword stored, out byte[] hash)
    {
        hash = [];
        var value = stored.PasswordHash.AsSpan();
        if (value.Length <= NonceSize + TagSize || !keys.TryGet(stored.PepperKeyId, out var key))
        {
            return false;
        }

        var plaintext = new byte[value.Length - NonceSize - TagSize];
        using var aes = new AesGcm(key, TagSize);
        try
        {
            aes.Decrypt(value[..NonceSize], value[NonceSize..^TagSize], value[^TagSize..], plaintext);
        }
        catch (AuthenticationTagMismatchException)
        {
            return false;
        }

        hash = plaintext;
        return true;
    }
}
