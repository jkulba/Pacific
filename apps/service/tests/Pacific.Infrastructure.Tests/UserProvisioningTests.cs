using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Pacific.Core.Accounts;
using Pacific.Core.Passwords;
using Pacific.Infrastructure;

namespace Pacific.Infrastructure.Tests;

public class UserProvisioningTests(TestDatabase database) : IClassFixture<TestDatabase>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_new_customer_and_its_user_are_stored_together()
    {
        var customer = new Customer { Name = $"Initech {Guid.NewGuid():N}" };
        var user = new User
        {
            CustomerId = 0,
            UserName = $"user-{Guid.NewGuid():N}",
            Password = new([1, 2, 3], "k1"),
            SecurityStamp = "stamp",
        };
        await using var context = database.CreateContext();

        await new UserRepository(context).AddCustomerWithUserAsync(customer, user, Cancellation);

        await using var readContext = database.CreateContext();
        var stored = await readContext.Users.SingleAsync(u => u.UserId == user.UserId, Cancellation);
        Assert.Equal(customer.CustomerId, stored.CustomerId);
        Assert.True(await readContext.Customers.AnyAsync(c => c.CustomerId == stored.CustomerId, Cancellation));
    }

    [Fact]
    public async Task A_user_the_database_rejects_leaves_no_customer_behind()
    {
        var customerName = $"Hooli {Guid.NewGuid():N}";
        var keys = PepperKeys.Parse(
            "k", new Dictionary<string, string?> { ["k"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)) });
        await using var context = database.CreateContext();
        var provisioning = new UserProvisioning(new UserRepository(context), new PepperedPasswordHasher(keys));

        // Longer than the UserName column, so the insert of the user fails.
        await Assert.ThrowsAsync<DbUpdateException>(() => provisioning.CreateUserAsync(
            customerName, new string('u', 257), "a long enough passphrase", Cancellation)); // betterleaks:allow (made up for these tests)

        await using var readContext = database.CreateContext();
        Assert.False(await readContext.Customers.AnyAsync(c => c.Name == customerName, Cancellation));
    }
}
