using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Pacific.Core.Accounts;
using Pacific.Core.Authentication;
using Pacific.Core.Passwords;

namespace Pacific.Core.Tests.Authentication;

public class SignInTests
{
    [Fact]
    public async Task An_unknown_user_name_takes_as_much_work_as_a_wrong_password()
    {
        var hasher = NewHasher();
        var user = NewUser(hasher.Hash("a long enough passphrase"));
        var signIn = new SignIn(new OneUser(user), hasher, TimeProvider.System);

        var wrongPassword = await FastestAsync(signIn, "known");
        var unknownName = await FastestAsync(signIn, "unknown");

        // A lookup alone takes microseconds, and the hashing tens of milliseconds or more.
        Assert.True(unknownName > wrongPassword / 3, $"unknown name {unknownName}, wrong password {wrongPassword}");
    }

    // A password is measured after it is normalized, but a keyboard may send it decomposed, which is longer.
    [Theory]
    [InlineData('\uAC01', 100)] // A Korean syllable, three characters when decomposed.
    [InlineData('\u1F82', 128)] // A Greek letter, four when decomposed, at the longest length allowed.
    public async Task An_accepted_password_signs_in_when_typed_decomposed(char character, int length)
    {
        var composed = new string(character, length);
        var typed = composed.Normalize(NormalizationForm.FormD);
        Assert.Null(PasswordRules.Check(composed, "known"));
        var hasher = NewHasher();
        var user = NewUser(hasher.Hash(composed));
        var signIn = new SignIn(new OneUser(user), hasher, TimeProvider.System);

        var signedIn = await signIn.VerifyAsync("known", typed, TestContext.Current.CancellationToken);

        Assert.Same(user, signedIn);
    }

    private static PepperedPasswordHasher NewHasher() =>
        new(PepperKeys.Parse(
            "k", new Dictionary<string, string?> { ["k"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)) }));

    private static User NewUser(HashedPassword password) =>
        new() { CustomerId = 1, UserName = "known", Password = password, SecurityStamp = "stamp" };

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
            Task.CompletedTask;

        public Task ReplacePasswordAsync(
            Guid userId, HashedPassword previous, HashedPassword replacement,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task DisableAsync(Guid userId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
