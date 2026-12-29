using System.Buffers.Binary;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Pacific.Core.Passwords;

namespace Pacific.Core.Tests.Passwords;

public class PepperedPasswordHasherTests
{
    private static readonly string Password = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

    private static readonly byte[] Key = RandomNumberGenerator.GetBytes(32);

    private readonly PepperedPasswordHasher _hasher = Hasher("k1", ("k1", Key));

    [Fact]
    public void Password_verifies_against_its_own_hash()
    {
        var stored = _hasher.Hash(Password);

        Assert.Equal("k1", stored.PepperKeyId);
        Assert.Equal(PasswordVerificationResult.Success, _hasher.Verify(stored, Password));
    }

    [Fact]
    public void Wrong_password_fails()
    {
        var stored = _hasher.Hash(Password);

        Assert.Equal(PasswordVerificationResult.Failed, _hasher.Verify(stored, Password + "x"));
    }

    [Fact]
    public void Wrong_key_under_the_same_id_fails()
    {
        var stored = _hasher.Hash(Password);
        var other = Hasher("k1", ("k1", RandomNumberGenerator.GetBytes(32)));

        Assert.Equal(PasswordVerificationResult.Failed, other.Verify(stored, Password));
    }

    [Fact]
    public void Unknown_key_id_fails()
    {
        var stored = _hasher.Hash(Password) with { PepperKeyId = "retired" };

        Assert.Equal(PasswordVerificationResult.Failed, _hasher.Verify(stored, Password));
    }

    [Theory]
    [InlineData(0)] // nonce
    [InlineData(20)] // ciphertext
    [InlineData(88)] // tag
    public void Tampered_value_fails(int position)
    {
        var stored = _hasher.Hash(Password);
        stored.PasswordHash[position] ^= 1;

        Assert.Equal(PasswordVerificationResult.Failed, _hasher.Verify(stored, Password));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(27)]
    [InlineData(40)]
    public void Truncated_value_fails(int length)
    {
        var stored = _hasher.Hash(Password);

        var truncated = stored with { PasswordHash = stored.PasswordHash[..length] };

        Assert.Equal(PasswordVerificationResult.Failed, _hasher.Verify(truncated, Password));
    }

    [Fact]
    public void Stored_value_is_a_220000_iteration_hash_encrypted_with_AES_GCM()
    {
        var stored = _hasher.Hash(Password);

        var hash = Decrypt(Key, stored.PasswordHash);

        // ASP.NET Core Identity's version 3 layout: marker, PRF, iteration count, salt length.
        Assert.Equal(0x01, hash[0]);
        Assert.Equal(2u, BinaryPrimitives.ReadUInt32BigEndian(hash.AsSpan(1))); // HMAC-SHA512
        Assert.Equal(220_000u, BinaryPrimitives.ReadUInt32BigEndian(hash.AsSpan(5)));
        // The column is varbinary(512).
        Assert.InRange(stored.PasswordHash.Length, 1, 512);
    }

    [Fact]
    public void Each_hash_uses_a_new_nonce_and_salt()
    {
        var first = _hasher.Hash(Password);
        var second = _hasher.Hash(Password);

        Assert.NotEqual(first.PasswordHash[..12], second.PasswordHash[..12]);
        Assert.NotEqual(Decrypt(Key, first.PasswordHash), Decrypt(Key, second.PasswordHash));
    }

    [Fact]
    public void Older_configured_key_verifies_and_asks_for_a_rehash()
    {
        var stored = _hasher.Hash(Password);
        var rotated = Hasher("k2", ("k1", Key), ("k2", RandomNumberGenerator.GetBytes(32)));

        Assert.Equal(PasswordVerificationResult.SuccessRehashNeeded, rotated.Verify(stored, Password));
        Assert.Equal(PasswordVerificationResult.Failed, rotated.Verify(stored, Password + "x"));
    }

    [Fact]
    public void Lower_iteration_count_verifies_and_asks_for_a_rehash()
    {
        var cheaper = new PasswordHasher<object>(Options.Create(new PasswordHasherOptions { IterationCount = 1_000 }));
        var hash = Convert.FromBase64String(cheaper.HashPassword(new object(), Password));
        var stored = new HashedPassword(Encrypt(Key, hash), "k1");

        Assert.Equal(PasswordVerificationResult.SuccessRehashNeeded, _hasher.Verify(stored, Password));
    }

    [Fact]
    public void Password_verifies_however_its_accents_were_typed()
    {
        var stored = _hasher.Hash("cr\u00e8me br\u00fbl\u00e9e for dessert");

        Assert.Equal(
            PasswordVerificationResult.Success,
            _hasher.Verify(stored, "cre\u0300me bru\u0302le\u0301e for dessert"));
    }

    [Fact]
    public void Password_that_is_not_valid_Unicode_fails()
    {
        var stored = _hasher.Hash(Password);

        Assert.Equal(PasswordVerificationResult.Failed, _hasher.Verify(stored, Password + '\ud800'));
    }

    // The stored layout: a 12 byte nonce, the ciphertext, then a 16 byte tag.
    private static byte[] Encrypt(byte[] key, byte[] plaintext)
    {
        var value = new byte[12 + plaintext.Length + 16];
        RandomNumberGenerator.Fill(value.AsSpan(0, 12));
        using var aes = new AesGcm(key, 16);
        aes.Encrypt(value.AsSpan(0, 12), plaintext, value.AsSpan(12, plaintext.Length), value.AsSpan(12 + plaintext.Length));
        return value;
    }

    private static byte[] Decrypt(byte[] key, byte[] value)
    {
        var plaintext = new byte[value.Length - 28];
        using var aes = new AesGcm(key, 16);
        aes.Decrypt(value.AsSpan(0, 12), value.AsSpan(12, plaintext.Length), value.AsSpan(value.Length - 16), plaintext);
        return plaintext;
    }

    private static PepperedPasswordHasher Hasher(string currentKeyId, params (string Id, byte[] Key)[] keys) =>
        new(PepperKeys.Parse(
            currentKeyId,
            keys.ToDictionary(key => key.Id, key => (string?)Convert.ToBase64String(key.Key))));
}
