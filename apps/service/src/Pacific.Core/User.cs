namespace Pacific.Core;

public class User
{
    /// <summary>Generated when the user is added, unless already set.</summary>
    public Guid UserId { get; set; }

    public required int CustomerId { get; set; }

    public required string UserName { get; set; }

    /// <summary>The form of the user name that is unique across all customers.</summary>
    public required string NormalizedUserName { get; set; }

    public required byte[] PasswordHash { get; set; }

    public required string PepperKeyId { get; set; }

    public required string SecurityStamp { get; set; }

    public int AccessFailedCount { get; set; }

    public DateTime? LockoutEndUtc { get; set; }

    public bool IsDisabled { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
