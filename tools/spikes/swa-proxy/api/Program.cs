// Throwaway, for issue #11: reports what reaches the API through the Static Web Apps proxy.
// It has no authentication and must not outlive the spike.
var app = WebApplication.CreateBuilder(args).Build();

const string CookieName = "__Host-Spike";

// The same attributes as the real session cookie.
var cookie = new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = "/" };

// Headers whose values are safe and useful to show. Others are listed by name only, because
// they can carry credentials.
string[] shown =
[
    "Host", "Origin", "Referer", "X-CSRF", "Sec-Fetch-Site", "Sec-Fetch-Mode",
    "X-Forwarded-For", "X-Forwarded-Host", "X-Forwarded-Proto", "Forwarded",
    "X-Azure-ClientIP", "X-Azure-SocketIP", "X-Client-IP", "CLIENT-IP",
];

app.MapPost("/api/spike/set", (HttpContext context) =>
{
    var value = Guid.NewGuid().ToString("N");
    context.Response.Cookies.Append(CookieName, value, cookie);
    context.Response.Headers.CacheControl = "no-store";
    // Returned so that the caller can tell whether the same value comes back.
    return Results.Ok(new { sent = value });
});

app.MapMethods("/api/spike/echo", ["GET", "POST"], (HttpContext context) =>
{
    var request = context.Request;
    context.Response.Headers.CacheControl = "no-store";
    return Results.Ok(new
    {
        spikeCookie = request.Cookies[CookieName],
        cookieNames = request.Cookies.Keys.Order(),
        headers = shown.Where(request.Headers.ContainsKey)
            .ToDictionary(name => name, name => request.Headers[name].ToString()),
        headerNames = request.Headers.Keys.Order(StringComparer.OrdinalIgnoreCase),
        remoteIp = context.Connection.RemoteIpAddress?.ToString(),
        scheme = request.Scheme,
    });
});

app.MapPost("/api/spike/clear", (HttpContext context) =>
{
    context.Response.Cookies.Delete(CookieName, cookie);
    return Results.NoContent();
});

app.Run();
