using Pacific.Core.Passwords;

namespace Pacific.Core.Accounts;

public class User
{
    private string _userName = "";

    /// <summary>Generated when the user is added, unless already set.</summary>
    public Guid UserId { get; set; }

    public required int CustomerId { get; set; }

    public required string UserName
    {
        get => _userName;
        set
        {
            _userName = value;
            NormalizedUserName = NormalizeUserName(value);
        }
    }

    /// <summary>The form of the user name that is unique across all customers.</summary>
    public string NormalizedUserName { get; private set; } = "";

    /// <summary>Sets and reads <see cref="PasswordHash"/> and <see cref="PepperKeyId"/> together.</summary>
    public required HashedPassword Password
    {
        get => new(PasswordHash, PepperKeyId);
        set => (PasswordHash, PepperKeyId) = value;
    }

    public byte[] PasswordHash { get; private set; } = [];

    public string PepperKeyId { get; private set; } = "";

    public required string SecurityStamp { get; set; }

    public int AccessFailedCount { get; set; }

    public DateTime? LockoutEndUtc { get; set; }

    public bool IsDisabled { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>User names that normalize to the same value are the same user name.</summary>
    public static string NormalizeUserName(string userName) => userName.Normalize().ToUpperInvariant();
}
