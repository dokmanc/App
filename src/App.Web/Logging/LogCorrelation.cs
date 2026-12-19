using Serilog.Context;

namespace App.Web.Logging;

/// <summary>
/// Pushes request ID (this HTTP request) and session ID (this browser, 31 days)
/// into Serilog LogContext so SQL traces pick them up.
/// </summary>
internal static class LogCorrelation
{
    /// <summary>
    /// The session cookie name.
    /// </summary>
    public const string SessionCookieName = ".App.SessionId";

    /// <summary>
    /// Adds correlation identifiers to each request scope and logging context.
    /// </summary>
    /// <param name="app">The app supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
    public static IApplicationBuilder UseLogCorrelation(this IApplicationBuilder app)
    {
        return app.Use(async (httpContext, next) =>
        {
            string sessionId = EnsureSessionId(httpContext);

            using (LogContext.PushProperty("RequestId", httpContext.TraceIdentifier))
            using (LogContext.PushProperty("SessionId", sessionId))
            {
                await next();
            }
        });
    }

    private static readonly TimeSpan sessionLifetime = TimeSpan.FromDays(31);

    /// <summary>
    /// Ensures a stable session identifier exists for the current request.
    /// </summary>
    /// <param name="httpContext">The http context supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
    private static string EnsureSessionId(HttpContext httpContext)
    {
        if (httpContext.Request.Cookies.TryGetValue(SessionCookieName, out string? existing) &&
            Guid.TryParseExact(existing, "N", out Guid parsed))
        {
            return parsed.ToString("N");
        }

        string sessionId = Guid.NewGuid().ToString("N");
        httpContext.Response.Cookies.Append(
            SessionCookieName,
            sessionId,
            new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = httpContext.Request.IsHttps,
                MaxAge = sessionLifetime,
                Path = "/",
            });

        return sessionId;
    }
}
