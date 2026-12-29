using Pacific.Core.Passwords;

namespace Pacific.Core.Accounts;

/// <summary>Stores customers and their users.</summary>
public interface IUserRepository
{
    Task AddCustomerAsync(Customer customer, CancellationToken cancellationToken = default);

    Task<Customer?> GetCustomerAsync(int customerId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds a customer by name, ignoring case. Names aren't unique, so this is the oldest match.
    /// </summary>
    Task<Customer?> FindCustomerByNameAsync(string name, CancellationToken cancellationToken = default);

    Task AddUserAsync(User user, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new customer and its first user in one step, so that neither is stored without the
    /// other. Sets the user's <see cref="User.CustomerId"/> to the new customer's.
    /// </summary>
    Task AddCustomerWithUserAsync(Customer customer, User user, CancellationToken cancellationToken = default);

    Task<User?> GetUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Finds a user by name, matched as <see cref="User.NormalizeUserName"/> describes.</summary>
    Task<User?> FindUserByNameAsync(string userName, CancellationToken cancellationToken = default);

    /// <summary>Saves every property of an existing user.</summary>
    Task UpdateUserAsync(User user, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds one to the user's failed count and sets their lockout, in one step, but only if the
    /// count is still <paramref name="failedCount"/>. Returns false if it has changed.
    /// </summary>
    Task<bool> TryRecordAttemptAsync(
        Guid userId, int failedCount, DateTime? lockoutEndUtc, CancellationToken cancellationToken = default);

    /// <summary>Clears the user's failed count and lockout.</summary>
    Task ResetFailuresAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stores the same password hashed afresh, unless what is stored is no longer
    /// <paramref name="previous"/>.
    /// </summary>
    Task ReplacePasswordAsync(
        Guid userId, HashedPassword previous, HashedPassword replacement,
        CancellationToken cancellationToken = default);

    Task DisableAsync(Guid userId, CancellationToken cancellationToken = default);
}
