using Microsoft.EntityFrameworkCore;
using Pacific.Core.Accounts;
using Pacific.Core.Passwords;

namespace Pacific.Infrastructure;

public class UserRepository(PacificDbContext context) : IUserRepository
{
    public async Task AddCustomerAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        context.Customers.Add(customer);
        await SaveAsync(cancellationToken);
    }

    public Task<Customer?> GetCustomerAsync(int customerId, CancellationToken cancellationToken = default) =>
        context.Customers.AsNoTracking()
            .SingleOrDefaultAsync(customer => customer.CustomerId == customerId, cancellationToken);

    // The database's collation ignores case.
    public Task<Customer?> FindCustomerByNameAsync(string name, CancellationToken cancellationToken = default) =>
        context.Customers.AsNoTracking()
            .Where(customer => customer.Name == name)
            .OrderBy(customer => customer.CustomerId)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task AddUserAsync(User user, CancellationToken cancellationToken = default)
    {
        context.Users.Add(user);
        await SaveAsync(cancellationToken);
    }

    public async Task AddCustomerWithUserAsync(
        Customer customer, User user, CancellationToken cancellationToken = default)
    {
        // Rolled back when disposed, unless committed.
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await AddCustomerAsync(customer, cancellationToken);
        user.CustomerId = customer.CustomerId;
        await AddUserAsync(user, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public Task<User?> GetUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        context.Users.AsNoTracking().SingleOrDefaultAsync(user => user.UserId == userId, cancellationToken);

    public Task<User?> FindUserByNameAsync(string userName, CancellationToken cancellationToken = default)
    {
        var normalized = User.NormalizeUserName(userName);
        return context.Users.AsNoTracking()
            .SingleOrDefaultAsync(user => user.NormalizedUserName == normalized, cancellationToken);
    }

    public async Task UpdateUserAsync(User user, CancellationToken cancellationToken = default)
    {
        // Not Update(), which inserts a user whose UserId is empty.
        context.Entry(user).State = EntityState.Modified;
        await SaveAsync(cancellationToken);
    }

    // These update the columns in one statement each, so that attempts made at the same time
    // don't overwrite one another.
    public async Task<bool> TryRecordAttemptAsync(
        Guid userId, int failedCount, DateTime? lockoutEndUtc, CancellationToken cancellationToken = default) =>
        await context.Users
            .Where(user => user.UserId == userId && user.AccessFailedCount == failedCount)
            .ExecuteUpdateAsync(
                update => update
                    .SetProperty(user => user.AccessFailedCount, failedCount + 1)
                    .SetProperty(user => user.LockoutEndUtc, lockoutEndUtc),
                cancellationToken) == 1;

    public Task ResetFailuresAsync(Guid userId, CancellationToken cancellationToken = default) =>
        context.Users
            .Where(user => user.UserId == userId)
            .ExecuteUpdateAsync(
                update => update
                    .SetProperty(user => user.AccessFailedCount, 0)
                    .SetProperty(user => user.LockoutEndUtc, (DateTime?)null),
                cancellationToken);

    public Task ReplacePasswordAsync(
        Guid userId, HashedPassword previous, HashedPassword replacement,
        CancellationToken cancellationToken = default) =>
        context.Users
            .Where(user => user.UserId == userId && user.PasswordHash == previous.PasswordHash)
            .ExecuteUpdateAsync(
                update => update
                    .SetProperty(user => user.PasswordHash, replacement.PasswordHash)
                    .SetProperty(user => user.PepperKeyId, replacement.PepperKeyId),
                cancellationToken);

    public Task DisableAsync(Guid userId, CancellationToken cancellationToken = default) =>
        context.Users
            .Where(user => user.UserId == userId)
            .ExecuteUpdateAsync(update => update.SetProperty(user => user.IsDisabled, true), cancellationToken);

    // Reads don't track, so writes mustn't either. Otherwise a second instance of a saved entity
    // can't be updated, and a rejected insert is retried by the next save.
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            context.ChangeTracker.Clear();
        }
    }
}
