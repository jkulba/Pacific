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

    [Theory]
    [InlineData("Grace.Hopper", "grace.HOPPER")]
    [InlineData("Zo\u00eb", "zoe\u0308")] // The same name, composed and decomposed.
    public async Task A_user_can_be_found_however_the_name_is_typed(string saved, string typed)
    {
        var customer = await AddCustomerAsync();
        var user = NewUser(customer, saved);
        await using var context = database.CreateContext();
        var repository = new UserRepository(context);
        await repository.AddUserAsync(user, Cancellation);

        var found = await repository.FindUserByNameAsync(typed, Cancellation);
        var unknown = await repository.FindUserByNameAsync("nobody", Cancellation);

        Assert.Equal(user.UserId, found?.UserId);
        Assert.Equal(saved, found?.UserName);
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

    [Theory]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    [InlineData("6f1c2d3e-0000-4000-8000-000000000001")]
    public async Task Updating_a_user_that_was_never_added_fails_without_adding_it(string userId)
    {
        var customer = await AddCustomerAsync();
        var user = NewUser(customer, $"missing-{userId}");
        user.UserId = Guid.Parse(userId);
        await using var context = database.CreateContext();
        var repository = new UserRepository(context);

        await Assert.ThrowsAnyAsync<DbUpdateException>(() => repository.UpdateUserAsync(user, Cancellation));

        Assert.Null(await repository.FindUserByNameAsync(user.UserName, Cancellation));
    }

    [Fact]
    public async Task A_local_time_is_stored_as_utc()
    {
        var utc = new DateTime(2030, 6, 7, 8, 9, 10, DateTimeKind.Utc);
        var customer = await AddCustomerAsync();
        var user = NewUser(customer, "local.time");
        user.LockoutEndUtc = utc.ToLocalTime();
        await using var context = database.CreateContext();
        var repository = new UserRepository(context);
        await repository.AddUserAsync(user, Cancellation);

        var read = await repository.GetUserAsync(user.UserId, Cancellation);

        Assert.Equal(utc, read?.LockoutEndUtc);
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
        PasswordHash = [1, 2, 3],
        PepperKeyId = "k1",
        SecurityStamp = "stamp",
    };
}
