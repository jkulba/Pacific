using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Pacific.Core.Passwords;
using Pacific.Infrastructure.Tests;

namespace Pacific.Api.Tests;

public class CreateUserCommandTests(TestDatabase database) : IClassFixture<TestDatabase>
{
    private const string Password = "a long enough passphrase"; // betterleaks:allow (made up for these tests)

    private readonly string _key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Creates_the_customer_and_a_user_who_can_be_verified()
    {
        var result = await RunAsync(Password, "--customer", "Initech", "--user", "peter");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Created user 'peter'", result.Output);
        await using var context = database.CreateContext();
        var user = await context.Users.SingleAsync(u => u.UserName == "peter", Cancellation);
        var customer = await context.Customers.SingleAsync(c => c.CustomerId == user.CustomerId, Cancellation);
        Assert.Equal("Initech", customer.Name);
        Assert.False(user.IsDisabled);
        Assert.NotEmpty(user.SecurityStamp);
        var keys = PepperKeys.Parse("test", new Dictionary<string, string?> { ["test"] = _key });
        Assert.Equal(PasswordVerificationResult.Success, new PepperedPasswordHasher(keys).Verify(user.Password, Password));
    }

    [Fact]
    public async Task Adds_a_second_user_to_the_same_customer()
    {
        await RunAsync(Password, "--customer", "Globex", "--user", "hank");
        var result = await RunAsync(Password, "--user", "frank", "--customer", "Globex");

        Assert.Equal(0, result.ExitCode);
        await using var context = database.CreateContext();
        var customer = await context.Customers.SingleAsync(c => c.Name == "Globex", Cancellation);
        Assert.Equal(2, await context.Users.CountAsync(u => u.CustomerId == customer.CustomerId, Cancellation));
    }

    [Fact]
    public async Task Refuses_a_user_name_that_differs_only_in_case_and_adds_nothing()
    {
        await RunAsync(Password, "--customer", "Umbrella", "--user", "alice");

        var result = await RunAsync(Password, "--customer", "Hooli", "--user", "ALICE");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("The user name 'ALICE' is already taken.", result.Error);
        await using var context = database.CreateContext();
        Assert.False(await context.Customers.AnyAsync(c => c.Name == "Hooli", Cancellation));
    }

    [Theory]
    [InlineData("too short", "at least 15")]
    [InlineData("passwordpassword", "too common")]
    [InlineData("my name is mallory ok", "contain the user name")]
    [InlineData("", "at least 15")]
    [InlineData(null, "No password was entered")]
    public async Task Refuses_a_password_that_breaks_the_rules_and_adds_nothing(string? password, string reason)
    {
        var result = await RunAsync(password, "--customer", "Vandelay", "--user", "mallory");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains(reason, result.Error);
        await using var context = database.CreateContext();
        Assert.False(await context.Customers.AnyAsync(c => c.Name == "Vandelay", Cancellation));
    }

    [Theory]
    [InlineData]
    [InlineData("--customer", "Acme")]
    [InlineData("--customer", "Acme", "--user")]
    [InlineData("--customer", "Acme", "--user", " padded")]
    [InlineData("--customer", " ", "--user", "bob")]
    [InlineData("--customer", "Acme", "--user", "bob", "--user", "carol")]
    [InlineData("--customer", "Acme", "--user", "bob", "--password", Password)]
    public async Task Refuses_bad_arguments_without_asking_for_a_password(params string[] args)
    {
        var asked = false;
        var error = new StringWriter();

        var exitCode = await CreateUserCommand.RunAsync(
            args, Configuration(), () => { asked = true; return Password; }, TextWriter.Null, error);

        Assert.Equal(2, exitCode);
        Assert.False(asked);
        Assert.Contains("usage: create-user", error.ToString());
        Assert.DoesNotContain(Password, error.ToString());
    }

    [Theory]
    [InlineData("ConnectionStrings:Pacific", "ConnectionStrings__Pacific")]
    [InlineData("Auth:Pepper:CurrentKeyId", "Auth__Pepper__CurrentKeyId")]
    public async Task Names_a_missing_setting(string setting, string variable)
    {
        var configuration = Configuration();
        configuration[setting] = "";
        var error = new StringWriter();

        var exitCode = await CreateUserCommand.RunAsync(
            ["--customer", "Acme", "--user", "bob"], configuration, () => Password, TextWriter.Null, error);

        Assert.Equal(1, exitCode);
        Assert.Contains(variable, error.ToString());
    }

    [Fact]
    public async Task Reports_an_unreachable_database_without_a_stack_trace()
    {
        var configuration = Configuration();
        // Nothing listens on port 1.
        configuration["ConnectionStrings:Pacific"] = "Server=localhost,1;User Id=sa;Password=x;Connect Timeout=2";
        var error = new StringWriter();

        var exitCode = await CreateUserCommand.RunAsync(
            ["--customer", "Acme", "--user", "bob"], configuration, () => Password, TextWriter.Null, error);

        Assert.Equal(1, exitCode);
        Assert.StartsWith("The database refused:", error.ToString());
    }

    private IConfigurationRoot Configuration() => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Pacific"] = database.DatabaseConnectionString,
            ["Auth:Pepper:CurrentKeyId"] = "test",
            ["Auth:Pepper:Keys:test"] = _key,
        })
        .Build();

    private async Task<(int ExitCode, string Output, string Error)> RunAsync(string? password, params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var exitCode = await CreateUserCommand.RunAsync(args, Configuration(), () => password, output, error);
        return (exitCode, output.ToString(), error.ToString());
    }
}
