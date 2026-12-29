using System.Text;

namespace Pacific.Core.Passwords;

/// <summary>Why a new password was refused.</summary>
public enum PasswordRuleViolation
{
    TooShort,
    TooLong,
    Blocklisted,
    ContainsUserName,
    InvalidCharacters,
}

/// <summary>What a new password must satisfy. There are deliberately no composition rules.</summary>
public static class PasswordRules
{
    public const int MinLength = 15;
    public const int MaxLength = 128;

    // Only entries of at least MinLength matter, because anything shorter is already refused.
    private static readonly HashSet<string> Blocklist = new(StringComparer.OrdinalIgnoreCase)
    {
        "000000000000000",
        "111111111111111",
        "123123123123123",
        "123456789012345",
        "1234567890123456",
        "12345678901234567890",
        "1q2w3e4r5t6y7u8i9o0p",
        "1qaz2wsx3edc4rfv",
        "aaaaaaaaaaaaaaa",
        "abcdefghijklmnop",
        "administrator123",
        "changemechangeme",
        "correct horse battery staple",
        "correcthorsebatterystaple",
        "iloveyouiloveyou",
        "letmeinletmeinletmein",
        "password12345678",
        "password1234567890",
        "passwordpassword",
        "passwordpassword1",
        "qwerty123456789",
        "qwertyqwertyqwerty",
        "qwertyuiop123456",
        "qwertyuiopasdfgh",
        "welcomewelcome1",
    };

    /// <summary>Returns the first rule the password breaks, or null if it is acceptable.</summary>
    public static PasswordRuleViolation? Check(string password, string userName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);

        if (!PasswordText.TryNormalize(password, out var normalized))
        {
            return PasswordRuleViolation.InvalidCharacters;
        }

        // Counted in code points, so that a character outside the BMP counts once.
        var length = normalized.EnumerateRunes().Count();
        return length switch
        {
            < MinLength => PasswordRuleViolation.TooShort,
            > MaxLength => PasswordRuleViolation.TooLong,
            _ when Blocklist.Contains(normalized) => PasswordRuleViolation.Blocklisted,
            _ when ContainsUserName(normalized, userName) => PasswordRuleViolation.ContainsUserName,
            _ => null,
        };
    }

    // Deliberately not User.NormalizeUserName, which decides when two user names are the same one.
    // Takes a password that is already in form C.
    private static bool ContainsUserName(string password, string userName) =>
        password.Contains(userName.Normalize(NormalizationForm.FormC), StringComparison.OrdinalIgnoreCase);
}
