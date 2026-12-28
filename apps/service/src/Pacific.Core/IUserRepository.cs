namespace Pacific.Core;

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

    Task<User?> GetUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Finds a user by name, matched as <see cref="User.NormalizeUserName"/> describes.</summary>
    Task<User?> FindUserByNameAsync(string userName, CancellationToken cancellationToken = default);

    /// <summary>Saves every property of an existing user.</summary>
    Task UpdateUserAsync(User user, CancellationToken cancellationToken = default);
}
