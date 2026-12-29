using Pacific.Core.Accounts;
using Pacific.Core.Passwords;

namespace Pacific.Core.Tests.Accounts;

/// <summary>
/// Behaves as the database repository does: what is read is a copy, names are matched the same way,
/// and the updates that are conditional there are conditional here. It isn't safe for use by several
/// threads at once.
/// </summary>
internal sealed class InMemoryUserRepository : IUserRepository
{
    private readonly List<Customer> _customers = [];
    private readonly List<User> _users = [];

    /// <summary>Runs once, on the stored user, just before an attempt is recorded, as another request might.</summary>
    public Action<User>? BeforeNextRecord { get; set; }

    /// <summary>How many times a user has been looked up by name.</summary>
    public int NameLookups { get; private set; }

    public IReadOnlyList<Customer> Customers => [.. _customers.Select(Copy)];

    public IReadOnlyList<User> Users => [.. _users.Select(Copy)];

    public Task AddCustomerAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        customer.CustomerId = _customers.Count + 1;
        _customers.Add(Copy(customer));
        return Task.CompletedTask;
    }

    public Task<Customer?> GetCustomerAsync(int customerId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_customers.Where(c => c.CustomerId == customerId).Select(Copy).SingleOrDefault());

    public Task<Customer?> FindCustomerByNameAsync(string name, CancellationToken cancellationToken = default) =>
        Task.FromResult(_customers
            .Where(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase))
            .Select(Copy)
            .FirstOrDefault());

    public Task AddUserAsync(User user, CancellationToken cancellationToken = default)
    {
        if (_users.Any(u => u.NormalizedUserName == user.NormalizedUserName))
        {
            throw new InvalidOperationException($"The user name '{user.UserName}' is already stored.");
        }

        user.UserId = user.UserId == Guid.Empty ? Guid.NewGuid() : user.UserId;
        _users.Add(Copy(user));
        return Task.CompletedTask;
    }

    public async Task AddCustomerWithUserAsync(
        Customer customer, User user, CancellationToken cancellationToken = default)
    {
        await AddCustomerAsync(customer, cancellationToken);
        user.CustomerId = customer.CustomerId;
        try
        {
            await AddUserAsync(user, cancellationToken);
        }
        catch
        {
            _customers.RemoveAt(_customers.Count - 1);
            throw;
        }
    }

    public Task<User?> GetUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_users.Where(u => u.UserId == userId).Select(Copy).SingleOrDefault());

    public Task<User?> FindUserByNameAsync(string userName, CancellationToken cancellationToken = default)
    {
        NameLookups++;
        var normalized = User.NormalizeUserName(userName);
        return Task.FromResult(_users.Where(u => u.NormalizedUserName == normalized).Select(Copy).SingleOrDefault());
    }

    public Task UpdateUserAsync(User user, CancellationToken cancellationToken = default)
    {
        _users[_users.FindIndex(u => u.UserId == user.UserId)] = Copy(user);
        return Task.CompletedTask;
    }

    public Task<bool> TryRecordAttemptAsync(
        Guid userId, int failedCount, DateTime? lockoutEndUtc, CancellationToken cancellationToken = default)
    {
        var user = Stored(userId);
        var before = BeforeNextRecord;
        BeforeNextRecord = null;
        before?.Invoke(user);

        if (user.AccessFailedCount != failedCount)
        {
            return Task.FromResult(false);
        }

        user.AccessFailedCount++;
        user.LockoutEndUtc = lockoutEndUtc;
        return Task.FromResult(true);
    }

    public Task ResetFailuresAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = Stored(userId);
        user.AccessFailedCount = 0;
        user.LockoutEndUtc = null;
        return Task.CompletedTask;
    }

    public Task ReplacePasswordAsync(
        Guid userId, HashedPassword previous, HashedPassword replacement,
        CancellationToken cancellationToken = default)
    {
        var user = Stored(userId);
        if (user.PasswordHash.SequenceEqual(previous.PasswordHash))
        {
            user.Password = replacement;
        }

        return Task.CompletedTask;
    }

    public Task DisableAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        Stored(userId).IsDisabled = true;
        return Task.CompletedTask;
    }

    private User Stored(Guid userId) => _users.Single(u => u.UserId == userId);

    private static Customer Copy(Customer customer) =>
        new() { CustomerId = customer.CustomerId, Name = customer.Name, CreatedAtUtc = customer.CreatedAtUtc };

    private static User Copy(User user) => new()
    {
        UserId = user.UserId,
        CustomerId = user.CustomerId,
        UserName = user.UserName,
        Password = new HashedPassword([.. user.PasswordHash], user.PepperKeyId),
        SecurityStamp = user.SecurityStamp,
        AccessFailedCount = user.AccessFailedCount,
        LockoutEndUtc = user.LockoutEndUtc,
        IsDisabled = user.IsDisabled,
        CreatedAtUtc = user.CreatedAtUtc,
    };
}
