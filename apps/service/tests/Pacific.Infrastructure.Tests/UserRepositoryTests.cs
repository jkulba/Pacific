using Microsoft.EntityFrameworkCore;
using Pacific.Core;
using Pacific.Infrastructure;

namespace Pacific.Infrastructure.Tests;

public class UserRepositoryTests(TestDatabase database) : IClassFixture<TestDatabase>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_saved_customer_can_be_read_back()
    {
        var customer = new Customer { Name = "Acme" };
        await using (var context = database.CreateContext())
        {
            await new UserRepository(context).AddCustomerAsync(customer, Cancellation);
        }

        await using var readContext = database.CreateContext();
        var read = await new UserRepository(readContext).GetCustomerAsync(customer.CustomerId, Cancellation);

        Assert.NotNull(read);
        Assert.True(read.CustomerId > 0);
        Assert.Equal("Acme", read.Name);
        Assert.Equal(customer.CreatedAtUtc, read.CreatedAtUtc);
        Assert.Equal(DateTimeKind.Utc, read.CreatedAtUtc.Kind);
    }

    [Fact]
    public async Task A_saved_user_can_be_read_back()
    {
        var customer = await AddCustomerAsync();
        var user = NewUser(customer, "Ada.Lovelace");
        user.PasswordHash = [.. Enumerable.Range(0, 512).Select(i => (byte)i)];
        user.PepperKeyId = "k1";
        user.SecurityStamp = "stamp-1";
        user.AccessFailedCount = 3;
        user.LockoutEndUtc = new DateTime(2030, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        user.IsDisabled = true;

        await using (var context = database.CreateContext())
        {
            await new UserRepository(context).AddUserAsync(user, Cancellation);
        }

        await using var readContext = database.CreateContext();
        var read = await new UserRepository(readContext).GetUserAsync(user.UserId, Cancellation);

        Assert.NotNull(read);
        Assert.NotEqual(Guid.Empty, read.UserId);
        Assert.Equivalent(user, read, strict: true);
        Assert.Equal(DateTimeKind.Utc, read.LockoutEndUtc!.Value.Kind);
    }

    [Fact]
    public async Task A_user_can_be_found_by_normalized_user_name()
    {
        var customer = await AddCustomerAsync();
        var user = NewUser(customer, "grace.hopper");
        await using var context = database.CreateContext();
        var repository = new UserRepository(context);
        await repository.AddUserAsync(user, Cancellation);

        var found = await repository.FindUserByNormalizedUserNameAsync("GRACE.HOPPER", Cancellation);
        var unknown = await repository.FindUserByNormalizedUserNameAsync("NOBODY", Cancellation);

        Assert.Equal(user.UserId, found?.UserId);
        Assert.Null(unknown);
    }

    [Fact]
    public async Task Changes_to_a_user_can_be_saved()
    {
        var customer = await AddCustomerAsync();
        var user = NewUser(customer, "alan.turing");
        await using var context = database.CreateContext();
        var repository = new UserRepository(context);
        await repository.AddUserAsync(user, Cancellation);

        // A separate instance from the one that was added, as a later request would have.
        var changed = await repository.GetUserAsync(user.UserId, Cancellation);
        Assert.NotNull(changed);
        changed.AccessFailedCount = 5;
        changed.LockoutEndUtc = new DateTime(2030, 1, 1, 0, 1, 0, DateTimeKind.Utc);
        changed.PepperKeyId = "k2";
        await repository.UpdateUserAsync(changed, Cancellation);

        await using var readContext = database.CreateContext();
        var read = await new UserRepository(readContext).GetUserAsync(user.UserId, Cancellation);
        Assert.Equivalent(changed, read, strict: true);
    }

    [Fact]
    public async Task A_user_name_is_unique_across_customers()
    {
        var first = await AddCustomerAsync();
        var second = await AddCustomerAsync();
        await using var context = database.CreateContext();
        var repository = new UserRepository(context);
        await repository.AddUserAsync(NewUser(first, "edsger"), Cancellation);

        await Assert.ThrowsAsync<DbUpdateException>(
            () => repository.AddUserAsync(NewUser(second, "edsger"), Cancellation));

        // The rejected user must not linger and break the next save.
        var other = NewUser(second, "barbara");
        await repository.AddUserAsync(other, Cancellation);
        Assert.NotNull(await repository.GetUserAsync(other.UserId, Cancellation));
    }

    private async Task<Customer> AddCustomerAsync()
    {
        var customer = new Customer { Name = "Acme" };
        await using var context = database.CreateContext();
        await new UserRepository(context).AddCustomerAsync(customer, Cancellation);
        return customer;
    }

    // All tests share one database, so each user needs a name of its own.
    private static User NewUser(Customer customer, string userName) => new()
    {
        CustomerId = customer.CustomerId,
        UserName = userName,
        NormalizedUserName = userName.ToUpperInvariant(),
        PasswordHash = [1, 2, 3],
        PepperKeyId = "k1",
        SecurityStamp = "stamp",
    };
}
