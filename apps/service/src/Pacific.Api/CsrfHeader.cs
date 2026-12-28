namespace Pacific.Api;

internal static class CsrfHeader
{
    private const string Name = "X-CSRF";

    /// <summary>
    /// Refuses unsafe requests without <c>X-CSRF: 1</c>. Another site can't add the header without
    /// a CORS preflight, which this API never allows.
    /// </summary>
    public static IApplicationBuilder UseCsrfHeader(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            var method = context.Request.Method;
            if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method)
                || context.Request.Headers[Name] == "1")
            {
                return next(context);
            }

            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        });
}
