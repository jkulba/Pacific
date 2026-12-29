using Microsoft.AspNetCore.Identity;
using Pacific.Core.Accounts;
using Pacific.Core.Passwords;

namespace Pacific.Core.Authentication;

/// <summary>Decides whether a user name and password may sign in.</summary>
public class SignIn(IUserRepository repository, PepperedPasswordHasher hasher, TimeProvider clock)
{
    // Longer than any accepted name or password as typed. They are refused before any work is done.
    private const int MaxUserNameLength = 256;

    // PasswordRules counts code points in form C. Typed decomposed, each can be up to four UTF-16 units.
    private const int MaxPasswordLength = 4 * PasswordRules.MaxLength;

    /// <summary>
    /// The user, or null if they may not sign in. The reason isn't given. An unknown user name and
    /// a locked or disabled user cost the same hashing work as a wrong password, so that they can't
    /// be told apart. Failures lock the account, as <see cref="Lockout"/> describes.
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

        // Counted before the password is checked, so that guesses made at the same time can't all
        // get in ahead of the lock.
        var failures = await RecordAttemptAsync(user, cancellationToken);

        // Verified even when the attempt is refused, so that it takes as long as any other.
        var verification = hasher.Verify(user.Password, password);

        if (failures is null)
        {
            return null;
        }

        if (verification == PasswordVerificationResult.Failed)
        {
            if (failures >= Lockout.DisableAt)
            {
                await repository.DisableAsync(user.UserId, cancellationToken);
            }

            return null;
        }

        await repository.ResetFailuresAsync(user.UserId, cancellationToken);
        // The one moment the password is to hand, so bring an old key or a lower cost up to date.
        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            var replacement = hasher.Hash(password);
            await repository.ReplacePasswordAsync(user.UserId, user.Password, replacement, cancellationToken);
            user.Password = replacement;
        }

        user.AccessFailedCount = 0;
        user.LockoutEndUtc = null;
        return user;
    }

    // Counts this attempt as a failure until it proves otherwise. Returns the new count, or null if
    // the user may not try, in which case nothing is counted.
    private async Task<int?> RecordAttemptAsync(User user, CancellationToken cancellationToken)
    {
        for (var current = user; current is not null;
            current = await repository.GetUserAsync(user.UserId, cancellationToken))
        {
            var now = clock.GetUtcNow().UtcDateTime;
            if (current.IsDisabled || current.LockoutEndUtc > now || current.AccessFailedCount >= Lockout.DisableAt)
            {
                return null;
            }

            var failures = current.AccessFailedCount + 1;
            var duration = Lockout.DurationAfter(failures);
            DateTime? lockoutEnd = duration > TimeSpan.Zero ? now + duration : null;
            if (await repository.TryRecordAttemptAsync(
                user.UserId, current.AccessFailedCount, lockoutEnd, cancellationToken))
            {
                return failures;
            }

            // Another attempt got in first. Read the count again.
        }

        return null;
    }
}
