using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Pacific.Core.Accounts;
using Pacific.Core.Authentication;
using Pacific.Core.Passwords;
using Pacific.Core.Tests.Accounts;

namespace Pacific.Core.Tests.Authentication;

public class SignInTests
{
    private const string Password = "a long enough passphrase"; // betterleaks:allow (made up for these tests)
    private const string WrongPassword = "not the right passphrase"; // betterleaks:allow (made up for these tests)

    private static readonly string OldKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    private readonly InMemoryUserRepository _repository = new();
    private readonly PepperedPasswordHasher _hasher = Hasher("k", ("k", OldKey));
    private readonly Clock _clock = new();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private DateTime Now => _clock.GetUtcNow().UtcDateTime;

    private User Stored => Assert.Single(_repository.Users);

    [Fact]
    public async Task The_right_password_returns_the_user_and_clears_earlier_failures()
    {
        await AddUserAsync(user =>
        {
            user.AccessFailedCount = 6;
            user.LockoutEndUtc = Now.AddMinutes(-1);
        });

        var user = await VerifyAsync("known", Password);

        Assert.NotNull(user);
        Assert.Equal(0, user.AccessFailedCount);
        Assert.Null(user.LockoutEndUtc);
        Assert.Equal(0, Stored.AccessFailedCount);
        Assert.Null(Stored.LockoutEndUtc);
    }

    [Fact]
    public async Task The_user_name_is_matched_ignoring_case()
    {
        await AddUserAsync();

        Assert.NotNull(await VerifyAsync("KNOWN", Password));
    }

    [Fact]
    public async Task An_unknown_user_name_is_refused()
    {
        await AddUserAsync();

        Assert.Null(await VerifyAsync("unknown", Password));
    }

    [Theory]
    [InlineData(null, Password)]
    [InlineData("", Password)]
    [InlineData("known", null)]
    [InlineData("known", "")]
    public async Task A_missing_name_or_password_is_refused_without_a_lookup(string? userName, string? password)
    {
        await AddUserAsync();

        Assert.Null(await VerifyAsync(userName, password));

        Assert.Equal(0, _repository.NameLookups);
        Assert.Equal(0, Stored.AccessFailedCount);
    }

    [Theory]
    [InlineData(256, 15, 1)]
    [InlineData(257, 15, 0)]
    [InlineData(5, 512, 1)]
    [InlineData(5, 513, 0)]
    public async Task A_name_or_password_that_is_too_long_is_not_looked_up(
        int nameLength, int passwordLength, int lookups)
    {
        Assert.Null(await VerifyAsync(new string('n', nameLength), new string('p', passwordLength)));

        Assert.Equal(lookups, _repository.NameLookups);
    }

    // A password is measured after it is normalized, but a keyboard may send it decomposed, which is longer.
    [Theory]
    [InlineData('\uAC01', 100)] // A Korean syllable, three characters when decomposed.
    [InlineData('\u1F82', 128)] // A Greek letter, four when decomposed, at the longest length allowed.
    public async Task An_accepted_password_signs_in_when_typed_decomposed(char character, int length)
    {
        var composed = new string(character, length);
        Assert.Null(PasswordRules.Check(composed, "known"));
        await AddUserAsync(user => user.Password = _hasher.Hash(composed));

        Assert.NotNull(await VerifyAsync("known", composed.Normalize(NormalizationForm.FormD)));
    }

    [Theory]
    [InlineData(0, 1, 0)]
    [InlineData(3, 4, 0)]
    [InlineData(4, 5, 1)]
    [InlineData(5, 6, 2)]
    public async Task A_wrong_password_is_counted_and_locks_from_the_fifth(int before, int after, int minutes)
    {
        await AddUserAsync(user => user.AccessFailedCount = before);

        Assert.Null(await VerifyAsync("known", WrongPassword));

        Assert.Equal(after, Stored.AccessFailedCount);
        Assert.Equal(minutes == 0 ? null : Now.AddMinutes(minutes), Stored.LockoutEndUtc);
        Assert.False(Stored.IsDisabled);
    }

    [Fact]
    public async Task A_locked_user_is_refused_and_the_attempt_is_not_counted()
    {
        var end = Now.AddTicks(1);
        await AddUserAsync(user =>
        {
            user.AccessFailedCount = 5;
            user.LockoutEndUtc = end;
        });

        Assert.Null(await VerifyAsync("known", Password));

        Assert.Equal(5, Stored.AccessFailedCount);
        Assert.Equal(end, Stored.LockoutEndUtc);
    }

    [Fact]
    public async Task A_lock_is_over_at_the_moment_it_ends()
    {
        await AddUserAsync(user =>
        {
            user.AccessFailedCount = 5;
            user.LockoutEndUtc = Now;
        });

        Assert.NotNull(await VerifyAsync("known", Password));
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 100)] // At the limit, even if disabling it didn't happen.
    public async Task A_disabled_or_used_up_account_is_refused_and_not_counted(bool disabled, int failures)
    {
        await AddUserAsync(user =>
        {
            user.IsDisabled = disabled;
            user.AccessFailedCount = failures;
        });

        Assert.Null(await VerifyAsync("known", Password));

        Assert.Equal(failures, Stored.AccessFailedCount);
    }

    [Fact]
    public async Task The_hundredth_failure_disables_the_account()
    {
        await AddUserAsync(user => user.AccessFailedCount = 99);

        Assert.Null(await VerifyAsync("known", WrongPassword));

        Assert.True(Stored.IsDisabled);
    }

    [Fact]
    public async Task The_hundredth_attempt_can_still_succeed()
    {
        await AddUserAsync(user => user.AccessFailedCount = 99);

        Assert.NotNull(await VerifyAsync("known", Password));

        Assert.False(Stored.IsDisabled);
    }

    [Fact]
    public async Task An_attempt_beaten_to_the_count_is_counted_after_the_other()
    {
        await AddUserAsync();
        _repository.BeforeNextRecord = user => user.AccessFailedCount++;

        Assert.Null(await VerifyAsync("known", WrongPassword));

        Assert.Equal(2, Stored.AccessFailedCount);
    }

    [Fact]
    public async Task An_attempt_beaten_by_the_one_that_locks_the_account_is_refused()
    {
        await AddUserAsync(user => user.AccessFailedCount = 4);
        _repository.BeforeNextRecord = user =>
        {
            user.AccessFailedCount = 5;
            user.LockoutEndUtc = Now.AddMinutes(1);
        };

        Assert.Null(await VerifyAsync("known", Password));

        Assert.Equal(5, Stored.AccessFailedCount);
    }

    [Fact]
    public async Task A_password_on_an_older_key_is_hashed_again_with_the_current_one()
    {
        await AddUserAsync();
        var newKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var rotated = Hasher("new", ("k", OldKey), ("new", newKey));

        var user = await VerifyAsync("known", Password, rotated);

        Assert.NotNull(user);
        Assert.Equal("new", Stored.PepperKeyId);
        Assert.Equal(Stored.PasswordHash, user.PasswordHash);
        Assert.NotNull(await VerifyAsync("known", Password, Hasher("new", ("new", newKey))));
    }

    [Fact]
    public async Task A_wrong_password_leaves_an_older_hash_alone()
    {
        await AddUserAsync();
        var before = Stored.PasswordHash;
        var rotated = Hasher("new", ("k", OldKey), ("new", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))));

        Assert.Null(await VerifyAsync("known", WrongPassword, rotated));

        Assert.Equal(before, Stored.PasswordHash);
        Assert.Equal("k", Stored.PepperKeyId);
    }

    [Fact]
    public async Task An_unknown_user_name_takes_as_much_work_as_a_wrong_password()
    {
        await AddUserAsync();

        var wrongPassword = await FastestAsync("known");
        var unknownName = await FastestAsync("unknown");

        // A lookup alone takes microseconds, and the hashing tens of milliseconds or more.
        Assert.True(unknownName > wrongPassword / 3, $"unknown name {unknownName}, wrong password {wrongPassword}");
    }

    private async Task<TimeSpan> FastestAsync(string userName)
    {
        var fastest = TimeSpan.MaxValue;
        for (var i = 0; i < 3; i++)
        {
            var watch = Stopwatch.StartNew();
            Assert.Null(await VerifyAsync(userName, WrongPassword));
            fastest = watch.Elapsed < fastest ? watch.Elapsed : fastest;
        }

        return fastest;
    }

    // Adds the user "known", whose password is Password unless changed.
    private Task AddUserAsync(Action<User>? change = null)
    {
        var user = new User
        {
            CustomerId = 1,
            UserName = "known",
            Password = _hasher.Hash(Password),
            SecurityStamp = "stamp",
        };
        change?.Invoke(user);
        return _repository.AddUserAsync(user, Cancellation);
    }

    private Task<User?> VerifyAsync(string? userName, string? password, PepperedPasswordHasher? hasher = null) =>
        new SignIn(_repository, hasher ?? _hasher, _clock).VerifyAsync(userName, password, Cancellation);

    private static PepperedPasswordHasher Hasher(string currentKeyId, params (string Id, string Key)[] keys) =>
        new(PepperKeys.Parse(currentKeyId, keys.ToDictionary(key => key.Id, key => (string?)key.Key)));

    // Stands still, so that the ends of locks can be compared exactly.
    private sealed class Clock : TimeProvider
    {
        private readonly DateTimeOffset _now = DateTimeOffset.UtcNow;

        public override DateTimeOffset GetUtcNow() => _now;
    }
}
