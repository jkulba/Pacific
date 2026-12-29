using Microsoft.EntityFrameworkCore;
using Pacific.Core.Accounts;
using Pacific.Core.Passwords;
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
        user.Password = new([.. Enumerable.Range(0, 512).Select(i => (byte)i)], "k1");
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
        changed.Password = new([4, 5, 6], "k2");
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

    [Fact]
    public async Task A_missing_customer_or_user_reads_as_null()
    {
        await using var context = database.CreateContext();
        var repository = new UserRepository(context);

        Assert.Null(await repository.GetCustomerAsync(int.MaxValue, Cancellation));
        Assert.Null(await repository.GetUserAsync(Guid.NewGuid(), Cancellation));
    }

    [Fact]
    public async Task A_customer_is_found_by_name_ignoring_case_and_the_oldest_wins()
    {
        var name = $"Initech {Guid.NewGuid():N}";
        var oldest = await AddCustomerAsync(name);
        await AddCustomerAsync(name.ToUpperInvariant());
        await using var context = database.CreateContext();
        var repository = new UserRepository(context);

        var found = await repository.FindCustomerByNameAsync(name.ToLowerInvariant(), Cancellation);
        var unknown = await repository.FindCustomerByNameAsync($"{name} Ltd", Cancellation);

        Assert.Equal(oldest.CustomerId, found?.CustomerId);
        Assert.Null(unknown);
    }

    [Fact]
    public async Task An_attempt_is_recorded_if_the_count_is_as_expected()
    {
        var user = await AddUserAsync(u => u.AccessFailedCount = 4);
        var other = await AddUserAsync(u => u.AccessFailedCount = 4);
        var lockoutEnd = new DateTime(2030, 1, 1, 0, 1, 0, DateTimeKind.Utc);
        await using var context = database.CreateContext();

        var recorded = await new UserRepository(context)
            .TryRecordAttemptAsync(user.UserId, 4, lockoutEnd, Cancellation);

        Assert.True(recorded);
        user.AccessFailedCount = 5;
        user.LockoutEndUtc = lockoutEnd;
        await AssertStoredAsync(user);
        await AssertStoredAsync(other);
    }

    [Fact]
    public async Task An_attempt_is_not_recorded_if_the_count_has_changed()
    {
        var user = await AddUserAsync(u => u.AccessFailedCount = 5);
        await using var context = database.CreateContext();
        var repository = new UserRepository(context);

        var stale = await repository.TryRecordAttemptAsync(user.UserId, 4, DateTime.UtcNow, Cancellation);
        var unknown = await repository.TryRecordAttemptAsync(Guid.NewGuid(), 5, null, Cancellation);

        Assert.False(stale);
        Assert.False(unknown);
        await AssertStoredAsync(user);
    }

    [Fact]
    public async Task Only_one_of_several_attempts_made_from_the_same_count_is_recorded()
    {
        var user = await AddUserAsync();

        // A context each, as separate requests would have.
        var recorded = await Task.WhenAll(Enumerable.Range(0, 10).Select(async _ =>
        {
            await using var context = database.CreateContext();
            return await new UserRepository(context).TryRecordAttemptAsync(user.UserId, 0, null, Cancellation);
        }));

        Assert.Single(recorded, true);
        user.AccessFailedCount = 1;
        await AssertStoredAsync(user);
    }

    [Fact]
    public async Task Resetting_failures_clears_the_count_and_lockout_of_that_user_only()
    {
        Action<User> locked = u =>
        {
            u.AccessFailedCount = 5;
            u.LockoutEndUtc = new DateTime(2030, 1, 1, 0, 1, 0, DateTimeKind.Utc);
        };
        var user = await AddUserAsync(locked);
        var other = await AddUserAsync(locked);
        await using var context = database.CreateContext();

        await new UserRepository(context).ResetFailuresAsync(user.UserId, Cancellation);

        user.AccessFailedCount = 0;
        user.LockoutEndUtc = null;
        await AssertStoredAsync(user);
        await AssertStoredAsync(other);
    }

    [Fact]
    public async Task A_password_is_replaced_if_it_is_still_the_previous_one()
    {
        // Both users have the same stored password, so only the id tells them apart.
        var user = await AddUserAsync();
        var other = await AddUserAsync();
        var replacement = new HashedPassword([4, 5, 6], "k2");
        await using var context = database.CreateContext();

        await new UserRepository(context)
            .ReplacePasswordAsync(user.UserId, user.Password, replacement, Cancellation);

        user.Password = replacement;
        await AssertStoredAsync(user);
        await AssertStoredAsync(other);
    }

    [Fact]
    public async Task A_password_that_has_since_changed_is_not_replaced()
    {
        var user = await AddUserAsync();
        var previous = new HashedPassword([9, 9, 9], "k1");
        await using var context = database.CreateContext();

        await new UserRepository(context)
            .ReplacePasswordAsync(user.UserId, previous, new([4, 5, 6], "k2"), Cancellation);

        await AssertStoredAsync(user);
    }

    [Fact]
    public async Task Disabling_a_user_changes_nothing_else_and_nobody_else()
    {
        var user = await AddUserAsync(u => u.AccessFailedCount = 100);
        var other = await AddUserAsync();
        await using var context = database.CreateContext();

        await new UserRepository(context).DisableAsync(user.UserId, Cancellation);

        user.IsDisabled = true;
        await AssertStoredAsync(user);
        await AssertStoredAsync(other);
    }

    private async Task<Customer> AddCustomerAsync(string name = "Acme")
    {
        var customer = new Customer { Name = name };
        await using var context = database.CreateContext();
        await new UserRepository(context).AddCustomerAsync(customer, Cancellation);
        return customer;
    }

    // Under a customer and a name of its own.
    private async Task<User> AddUserAsync(Action<User>? change = null)
    {
        var user = NewUser(await AddCustomerAsync(), $"user-{Guid.NewGuid():N}");
        change?.Invoke(user);
        await using var context = database.CreateContext();
        await new UserRepository(context).AddUserAsync(user, Cancellation);
        return user;
    }

    // Every property, read afresh.
    private async Task AssertStoredAsync(User expected)
    {
        await using var context = database.CreateContext();
        var stored = await new UserRepository(context).GetUserAsync(expected.UserId, Cancellation);
        Assert.Equivalent(expected, stored, strict: true);
    }

    // All tests share one database, so each user needs a name of its own.
    private static User NewUser(Customer customer, string userName) => new()
    {
        CustomerId = customer.CustomerId,
        UserName = userName,
        Password = new([1, 2, 3], "k1"),
        SecurityStamp = "stamp",
    };
}
