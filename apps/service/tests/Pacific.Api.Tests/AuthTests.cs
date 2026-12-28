using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pacific.Core;
using Pacific.Infrastructure.Tests;

namespace Pacific.Api.Tests;

public class AuthTests(TestDatabase database) : IClassFixture<TestDatabase>, IAsyncDisposable
{
    private const string Password = "a long enough passphrase"; // betterleaks:allow (made up for these tests)

    private readonly ApiFactory _factory = new(connectionString: database.DatabaseConnectionString);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    [Fact]
    public async Task Signing_in_returns_the_user_and_sets_a_locked_down_session_cookie()
    {
        var userName = await AddUserAsync();
        using var client = CreateClient();

        using var response = await LoginAsync(client, userName, Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await AssertCurrentUserAsync(response, userName);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        var parts = cookie.Split("; ");
        Assert.StartsWith("__Host-", parts[0]);
        // No expires or max-age, so the browser forgets it when it closes.
        Assert.Equal(["httponly", "path=/", "samesite=strict", "secure"], parts.Skip(1).Order());
    }

    [Fact]
    public async Task The_session_cookie_identifies_the_user_on_later_requests()
    {
        var userName = await AddUserAsync();
        using var client = CreateClient();
        using var login = await LoginAsync(client, userName.ToUpperInvariant(), Password);

        using var response = await client.GetAsync("/api/auth/me", Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await AssertCurrentUserAsync(response, userName);
    }

    [Fact]
    public async Task Asking_who_you_are_without_a_session_is_unauthorized_not_redirected()
    {
        using var client = CreateClient();

        using var response = await client.GetAsync("/api/auth/me", Cancellation);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(response.Headers.Location);
    }

    [Fact]
    public async Task Every_failed_sign_in_gets_the_same_response()
    {
        var userName = await AddUserAsync();
        var disabled = await AddUserAsync();
        await ChangeUserAsync(disabled, user => user.IsDisabled = true);
        using var client = CreateClient();
        (string? Name, string? Password)[] attempts =
        [
            (userName, "not the right passphrase"),
            ("nobody", Password),
            (disabled, Password),
            (userName, null),
            (null, Password),
            ("", ""),
            (new string('n', 300), Password),
            (userName, new string('p', 5000)),
        ];

        foreach (var (name, password) in attempts)
        {
            using var response = await LoginAsync(client, name, password);

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal("", await response.Content.ReadAsStringAsync(Cancellation));
            Assert.False(response.Headers.Contains("Set-Cookie"));
        }
    }

    [Fact]
    public async Task Signing_out_ends_the_session()
    {
        var userName = await AddUserAsync();
        using var client = CreateClient();
        using var login = await LoginAsync(client, userName, Password);

        using var logout = await PostAsync(client, "/api/auth/logout");
        using var me = await client.GetAsync("/api/auth/me", Cancellation);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Contains("expires=Thu, 01 Jan 1970", Assert.Single(logout.Headers.GetValues("Set-Cookie")));
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task Signing_out_without_a_session_succeeds()
    {
        using var client = CreateClient();

        using var response = await PostAsync(client, "/api/auth/logout");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/auth/login", null)]
    [InlineData("/api/auth/login", "0")]
    [InlineData("/api/auth/logout", null)]
    public async Task Unsafe_requests_need_the_csrf_header(string path, string? header)
    {
        var userName = await AddUserAsync();
        using var client = CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(new { userName, password = Password }),
        };
        if (header is not null)
        {
            request.Headers.Add("X-CSRF", header);
        }

        using var response = await client.SendAsync(request, Cancellation);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task A_user_who_is_disabled_loses_their_session()
    {
        await AssertSessionEndsAfterAsync(user => user.IsDisabled = true);
    }

    [Fact]
    public async Task A_changed_security_stamp_ends_the_session()
    {
        await AssertSessionEndsAfterAsync(user => user.SecurityStamp = "changed");
    }

    [Fact]
    public async Task A_session_lasts_eight_hours_however_much_it_is_used()
    {
        var userName = await AddUserAsync();
        var clock = new Clock();
        await using var factory = _factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.ConfigureAll<CookieAuthenticationOptions>(options => options.TimeProvider = clock)));
        using var client = CreateClient(factory);
        using var login = await LoginAsync(client, userName, Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        // Past half way, which is when a sliding cookie would be renewed.
        clock.Advance(TimeSpan.FromHours(7.9));
        using var before = await client.GetAsync("/api/auth/me", Cancellation);
        clock.Advance(TimeSpan.FromHours(0.2));
        using var after = await client.GetAsync("/api/auth/me", Cancellation);

        Assert.Equal(HttpStatusCode.OK, before.StatusCode);
        Assert.False(before.Headers.Contains("Set-Cookie"));
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }

    [Fact]
    public async Task No_origin_is_allowed_to_call_across_sites()
    {
        using var client = CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/auth/login");
        request.Headers.Add("Origin", "https://elsewhere.example");
        request.Headers.Add("Access-Control-Request-Method", "POST");

        using var response = await client.SendAsync(request, Cancellation);

        Assert.DoesNotContain(response.Headers, header => header.Key.StartsWith("Access-Control-"));
    }

    private async Task AssertSessionEndsAfterAsync(Action<User> change)
    {
        var userName = await AddUserAsync();
        using var client = CreateClient();
        using var login = await LoginAsync(client, userName, Password);

        await ChangeUserAsync(userName, change);
        using var response = await client.GetAsync("/api/auth/me", Cancellation);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // The cookie is Secure, so the client only sends it back over https.
    private HttpClient CreateClient(WebApplicationFactory<Program>? factory = null) =>
        (factory ?? _factory).CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
        });

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string? userName, string? password) =>
        PostAsync(client, "/api/auth/login", new { userName, password });

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.Add("X-CSRF", "1");
        request.Content = body is null ? null : JsonContent.Create(body);
        return await client.SendAsync(request, Cancellation);
    }

    // All tests share one database, so each user needs a name of its own.
    private async Task<string> AddUserAsync()
    {
        var userName = $"user-{Guid.NewGuid():N}";
        await using var scope = _factory.Services.CreateAsyncScope();
        var provisioning = ActivatorUtilities.CreateInstance<UserProvisioning>(scope.ServiceProvider);
        Assert.Null(await provisioning.CreateUserAsync("Acme", userName, Password, Cancellation));
        return userName;
    }

    private async Task ChangeUserAsync(string userName, Action<User> change)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var user = await repository.FindUserByNameAsync(userName, Cancellation);
        change(user!);
        await repository.UpdateUserAsync(user!, Cancellation);
    }

    // The whole body, so that nothing else, such as the password hash, can be in it.
    private async Task AssertCurrentUserAsync(HttpResponseMessage response, string userName)
    {
        await using var context = database.CreateContext();
        var user = await context.Users.SingleAsync(u => u.UserName == userName, Cancellation);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, JsonElement>>(Cancellation);

        Assert.NotNull(body);
        Assert.Equal(["customerId", "customerName", "userId", "userName"], body.Keys.Order());
        Assert.Equal(user.UserId, body["userId"].GetGuid());
        Assert.Equal(userName, body["userName"].GetString());
        Assert.Equal(user.CustomerId, body["customerId"].GetInt32());
        Assert.Equal("Acme", body["customerName"].GetString());
    }

    private sealed class Clock : TimeProvider
    {
        private DateTimeOffset _now = DateTimeOffset.UtcNow;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now += by;
    }
}
