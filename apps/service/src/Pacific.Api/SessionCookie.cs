using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Pacific.Core.Accounts;

namespace Pacific.Api;

/// <summary>The session, which lives in a cookie holding only the claims named here.</summary>
internal static class SessionCookie
{
    private const string UserId = "UserId";
    private const string CustomerId = "CustomerId";
    private const string SecurityStamp = "SecurityStamp";

    public static void AddSessionCookie(this IServiceCollection services)
    {
        services.AddAuthorization();
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "__Host-Pacific";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.Path = "/";

                // Counted from sign-in, however much the session is used.
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.SlidingExpiration = false;

                // This is an API, so answer with a status code instead of redirecting.
                options.Events.OnRedirectToLogin = context => Refuse(context, StatusCodes.Status401Unauthorized);
                options.Events.OnRedirectToAccessDenied = context => Refuse(context, StatusCodes.Status403Forbidden);
                options.Events.OnValidatePrincipal = ValidateAsync;
            });
    }

    public static ClaimsPrincipal CreatePrincipal(User user) =>
        new(new ClaimsIdentity(
            [
                new Claim(UserId, user.UserId.ToString()),
                new Claim(CustomerId, user.CustomerId.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                new Claim(SecurityStamp, user.SecurityStamp),
            ],
            CookieAuthenticationDefaults.AuthenticationScheme));

    public static Guid? GetUserId(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(UserId), out var userId) ? userId : null;

    private static Task Refuse(RedirectContext<CookieAuthenticationOptions> context, int statusCode)
    {
        context.Response.StatusCode = statusCode;
        return Task.CompletedTask;
    }

    // On every authenticated request, so that disabling a user or changing their stamp takes effect.
    private static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var repository = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
        var user = context.Principal is { } principal && GetUserId(principal) is { } userId
            ? await repository.GetUserAsync(userId, context.HttpContext.RequestAborted)
            : null;

        if (user is null || user.IsDisabled
            || user.SecurityStamp != context.Principal?.FindFirstValue(SecurityStamp))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(context.Scheme.Name);
        }
    }
}
