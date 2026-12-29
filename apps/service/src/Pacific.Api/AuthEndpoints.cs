using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;
using Pacific.Core.Accounts;
using Pacific.Core.Authentication;

namespace Pacific.Api;

internal static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var auth = endpoints.MapGroup("/api/auth");
        auth.MapPost("/login", LoginAsync).RequireRateLimiting(LoginRateLimit.Policy);
        // The cast makes this a route handler; on its own it matches RequestDelegate, which drops the result.
        auth.MapPost("/logout", (Delegate)LogoutAsync);
        auth.MapGet("/me", GetCurrentUserAsync).RequireAuthorization();
    }

    private static async Task<Results<Ok<CurrentUser>, UnauthorizedHttpResult>> LoginAsync(
        LoginRequest request, SignIn signIn, IUserRepository repository, HttpContext context)
    {
        if (await signIn.VerifyAsync(request.UserName, request.Password, context.RequestAborted) is not { } user)
        {
            return TypedResults.Unauthorized();
        }

        var current = await DescribeAsync(user, repository, context.RequestAborted);
        await context.SignInAsync(SessionCookie.CreatePrincipal(user));
        return TypedResults.Ok(current);
    }

    private static async Task<NoContent> LogoutAsync(HttpContext context)
    {
        await context.SignOutAsync();
        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<CurrentUser>, UnauthorizedHttpResult>> GetCurrentUserAsync(
        ClaimsPrincipal principal, IUserRepository repository, CancellationToken cancellationToken)
    {
        var user = SessionCookie.GetUserId(principal) is { } userId
            ? await repository.GetUserAsync(userId, cancellationToken)
            : null;
        return user is null
            ? TypedResults.Unauthorized()
            : TypedResults.Ok(await DescribeAsync(user, repository, cancellationToken));
    }

    private static async Task<CurrentUser> DescribeAsync(
        User user, IUserRepository repository, CancellationToken cancellationToken)
    {
        var customer = await repository.GetCustomerAsync(user.CustomerId, cancellationToken)
            ?? throw new InvalidOperationException($"Customer {user.CustomerId} of user {user.UserId} is missing.");
        return new CurrentUser(user.UserId, user.UserName, customer.CustomerId, customer.Name);
    }

    private sealed record LoginRequest(string? UserName, string? Password);

    // What the API says about a user. Keep the password hash and security stamp out of it.
    private sealed record CurrentUser(Guid UserId, string UserName, int CustomerId, string CustomerName);
}
