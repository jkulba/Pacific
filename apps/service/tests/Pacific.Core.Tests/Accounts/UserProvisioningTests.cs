using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Pacific.Core.Accounts;
using Pacific.Core.Passwords;

namespace Pacific.Core.Tests.Accounts;

public class UserProvisioningTests
{
    private const string Password = "a long enough passphrase"; // betterleaks:allow (made up for these tests)

    private readonly InMemoryUserRepository _repository = new();

    private readonly PepperedPasswordHasher _hasher = new(PepperKeys.Parse(
        "k", new Dictionary<string, string?> { ["k"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)) }));

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Adds_the_customer_and_a_user_who_can_be_verified()
    {
        Assert.Null(await CreateAsync("Initech", "peter", Password));

        var customer = Assert.Single(_repository.Customers);
        var user = Assert.Single(_repository.Users);
        Assert.Equal("Initech", customer.Name);
        Assert.Equal(customer.CustomerId, user.CustomerId);
        Assert.Equal("peter", user.UserName);
        Assert.False(user.IsDisabled);
        Assert.Equal(PasswordVerificationResult.Success, _hasher.Verify(user.Password, Password));
    }

    [Fact]
    public async Task Adds_to_the_customer_of_the_same_name_ignoring_case()
    {
        await CreateAsync("Globex", "hank", Password);

        Assert.Null(await CreateAsync("GLOBEX", "frank", Password));

        var customer = Assert.Single(_repository.Customers);
        Assert.Equal(2, _repository.Users.Count);
        Assert.All(_repository.Users, user => Assert.Equal(customer.CustomerId, user.CustomerId));
    }

    [Fact]
    public async Task Gives_each_user_their_own_security_stamp()
    {
        await CreateAsync("Globex", "hank", Password);
        await CreateAsync("Globex", "frank", Password);

        var stamps = _repository.Users.Select(user => user.SecurityStamp).ToList();

        Assert.All(stamps, stamp => Assert.Equal(64, stamp.Length)); // 32 bytes in hex
        Assert.Equal(2, stamps.Distinct().Count());
    }

    [Fact]
    public async Task Refuses_a_taken_user_name_and_adds_nothing()
    {
        await CreateAsync("Umbrella", "alice", Password);

        var refusal = await CreateAsync("Hooli", "ALICE", Password);

        Assert.Equal("The user name 'ALICE' is already taken.", refusal);
        Assert.Single(_repository.Customers);
        Assert.Single(_repository.Users);
    }

    [Theory]
    [InlineData("too short", "The password must be at least 15 characters.")]
    [InlineData("passwordpassword", "The password is too common.")]
    [InlineData("my name is mallory ok", "The password must not contain the user name.")]
    public async Task Says_why_a_password_is_refused_and_adds_nothing(string password, string reason)
    {
        Assert.Equal(reason, await CreateAsync("Vandelay", "mallory", password));

        AssertNothingAdded();
    }

    [Fact]
    public async Task Refuses_a_password_that_is_too_long()
    {
        var refusal = await CreateAsync("Vandelay", "mallory", new string('x', PasswordRules.MaxLength + 1));

        Assert.Equal("The password must be at most 128 characters.", refusal);
        AssertNothingAdded();
    }

    // Built here, because a lone surrogate doesn't survive being test data.
    [Fact]
    public async Task Refuses_a_password_that_is_not_valid_Unicode()
    {
        var refusal = await CreateAsync("Vandelay", "mallory", Password + '\ud800');

        Assert.Equal("The password has characters that are not valid Unicode.", refusal);
        AssertNothingAdded();
    }

    private Task<string?> CreateAsync(string customerName, string userName, string password) =>
        new UserProvisioning(_repository, _hasher).CreateUserAsync(customerName, userName, password, Cancellation);

    private void AssertNothingAdded()
    {
        Assert.Empty(_repository.Customers);
        Assert.Empty(_repository.Users);
    }
}
