using Microsoft.AspNetCore.Identity;

namespace Pacific.Core;

/// <summary>Decides whether a user name and password may sign in.</summary>
public class SignIn(IUserRepository repository, PepperedPasswordHasher hasher)
{
    // No name or password that was accepted is longer. They are refused before any work is done.
    private const int MaxUserNameLength = 256;
    private const int MaxPasswordLength = 2 * PasswordRules.MaxLength;

    /// <summary>
    /// The user, or null if they may not sign in. The reason isn't given, and an unknown user
    /// name costs the same hashing work as a wrong password, so that names can't be discovered.
    /// </summary>
    public async Task<User?> VerifyAsync(
        string? userName, string? password, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(userName) || userName.Length > MaxUserNameLength
            || string.IsNullOrEmpty(password) || password.Length > MaxPasswordLength)
        {
            return null;
        }

        var user = await repository.FindUserByNameAsync(userName, cancellationToken);
        if (user is null)
        {
            hasher.VerifyNothing(password);
            return null;
        }

        // Checked after the password, so that a disabled user takes as long as any other.
        return hasher.Verify(user.Password, password) != PasswordVerificationResult.Failed && !user.IsDisabled
            ? user
            : null;
    }
}
