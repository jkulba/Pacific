using Microsoft.EntityFrameworkCore;
using Pacific.Core;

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

    public async Task AddUserAsync(User user, CancellationToken cancellationToken = default)
    {
        context.Users.Add(user);
        await SaveAsync(cancellationToken);
    }

    public Task<User?> GetUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        context.Users.AsNoTracking().SingleOrDefaultAsync(user => user.UserId == userId, cancellationToken);

    public Task<User?> FindUserByNormalizedUserNameAsync(
        string normalizedUserName,
        CancellationToken cancellationToken = default) =>
        context.Users.AsNoTracking()
            .SingleOrDefaultAsync(user => user.NormalizedUserName == normalizedUserName, cancellationToken);

    public async Task UpdateUserAsync(User user, CancellationToken cancellationToken = default)
    {
        context.Users.Update(user);
        await SaveAsync(cancellationToken);
    }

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
