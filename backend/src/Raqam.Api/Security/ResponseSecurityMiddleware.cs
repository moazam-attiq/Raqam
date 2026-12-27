namespace Raqam.Api.Security;

internal sealed class ResponseSecurityMiddleware(RequestDelegate next, ProductionSecurity? production = null)
{
    internal const string ContentSecurityPolicy =
        "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; " +
        "img-src 'self' data: blob:; font-src 'self'; connect-src 'self'; worker-src 'self'; " +
        "manifest-src 'self'; object-src 'none'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";

    internal static bool IsPrivateResponse(PathString path) =>
        path.StartsWithSegments("/api") || path.StartsWithSegments("/health");

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            if (IsPrivateResponse(context.Request.Path))
            {
                headers.CacheControl = "no-store";
                headers.Pragma = "no-cache";
            }
            if (production is not null)
            {
                headers["Content-Security-Policy"] = ContentSecurityPolicy;
                headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
                if (context.Request.IsHttps) headers.StrictTransportSecurity = "max-age=31536000";
            }
            return Task.CompletedTask;
        });

        if (production is not null)
        {
            // Forwarded headers, if explicitly configured, have already been validated.
            if (!context.Request.IsHttps)
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }
            if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method)
                && !HttpMethods.IsOptions(context.Request.Method) && !HttpMethods.IsTrace(context.Request.Method))
            {
                // Defense in depth including login/2FA's existing CSRF exemption. Non-browser
                // authenticated clients must still provide the normal antiforgery token.
                var origin = context.Request.Headers.Origin;
                var crossSite = string.Equals(context.Request.Headers["Sec-Fetch-Site"], "cross-site", StringComparison.OrdinalIgnoreCase);
                if (crossSite || (origin.Count > 0 && (origin.Count != 1 || !production.AllowsOrigin(origin.ToString()))))
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return;
                }
            }
        }
        await next(context);
    }
}
