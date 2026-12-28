using Microsoft.AspNetCore.RateLimiting;

namespace Pacific.Api;

internal static class LoginRateLimit
{
    public const string Policy = "login";

    /// <summary>One limit for every client together, on top of the lockout of each account.</summary>
    public static void AddLoginRateLimit(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddFixedWindowLimiter(Policy, limiter =>
            {
                limiter.PermitLimit = 100;
                limiter.Window = TimeSpan.FromMinutes(1);
            });
        });
}
