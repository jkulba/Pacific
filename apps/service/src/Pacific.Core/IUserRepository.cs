namespace Pacific.Core;

/// <summary>Stores customers and their users.</summary>
public interface IUserRepository
{
    Task AddCustomerAsync(Customer customer, CancellationToken cancellationToken = default);

    Task<Customer?> GetCustomerAsync(int customerId, CancellationToken cancellationToken = default);

    Task AddUserAsync(User user, CancellationToken cancellationToken = default);

    Task<User?> GetUserAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<User?> FindUserByNormalizedUserNameAsync(
        string normalizedUserName,
        CancellationToken cancellationToken = default);

    /// <summary>Saves every property of an existing user.</summary>
    Task UpdateUserAsync(User user, CancellationToken cancellationToken = default);
}
