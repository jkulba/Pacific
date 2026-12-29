using System.Diagnostics;
using System.Security.Cryptography;
using Pacific.Core.Accounts;
using Pacific.Core.Authentication;
using Pacific.Core.Passwords;

namespace Pacific.Core.Tests.Authentication;

public class SignInTests
{
    [Fact]
    public async Task An_unknown_user_name_takes_as_much_work_as_a_wrong_password()
    {
        var keys = PepperKeys.Parse(
            "k", new Dictionary<string, string?> { ["k"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)) });
        var hasher = new PepperedPasswordHasher(keys);
        var user = new User
        {
            CustomerId = 1,
            UserName = "known",
            Password = hasher.Hash("a long enough passphrase"),
            SecurityStamp = "stamp",
        };
        var signIn = new SignIn(new OneUser(user), hasher, TimeProvider.System);

        var wrongPassword = await FastestAsync(signIn, "known");
        var unknownName = await FastestAsync(signIn, "unknown");

        // A lookup alone takes microseconds, and the hashing tens of milliseconds or more.
        Assert.True(unknownName > wrongPassword / 3, $"unknown name {unknownName}, wrong password {wrongPassword}");
    }

    private static async Task<TimeSpan> FastestAsync(SignIn signIn, string userName)
    {
        var fastest = TimeSpan.MaxValue;
        for (var i = 0; i < 3; i++)
        {
            var watch = Stopwatch.StartNew();
            Assert.Null(await signIn.VerifyAsync(userName, "not the passphrase", TestContext.Current.CancellationToken));
            fastest = watch.Elapsed < fastest ? watch.Elapsed : fastest;
        }

        return fastest;
    }

    private sealed class OneUser(User user) : IUserRepository
    {
        public Task<User?> FindUserByNameAsync(string userName, CancellationToken cancellationToken = default) =>
            Task.FromResult(userName == user.UserName ? user : null);

        public Task AddCustomerAsync(Customer customer, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Customer?> GetCustomerAsync(int customerId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Customer?> FindCustomerByNameAsync(string name, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task AddUserAsync(User user, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<User?> GetUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task UpdateUserAsync(User user, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> TryRecordAttemptAsync(
            Guid userId, int failedCount, DateTime? lockoutEndUtc, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task ResetFailuresAsync(Guid userId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task ReplacePasswordAsync(
            Guid userId, HashedPassword previous, HashedPassword replacement,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task DisableAsync(Guid userId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
