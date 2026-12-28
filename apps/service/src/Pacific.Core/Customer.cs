namespace Pacific.Core;

public class Customer
{
    /// <summary>Assigned by the database when the customer is added.</summary>
    public int CustomerId { get; set; }

    public required string Name { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
