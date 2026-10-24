using Serilog.Context;

namespace App.Web.Logging;

/// <summary>
/// Pushes request ID (this HTTP request) and session ID (this browser, 31 days)
/// into Serilog LogContext so SQL traces pick them up.
/// </summary>
internal static class LogCorrelation
{
    public const string SessionCookieName = ".App.SessionId";

    private static readonly TimeSpan sessionLifetime = TimeSpan.FromDays(31);

    /// <summary>
    /// Executes use log correlation.
    /// </summary>
    /// <param name="app">The app value.</param>
    /// <returns>The operation result.</returns>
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

    /// <summary>
    /// Executes ensure session id.
    /// </summary>
    /// <param name="httpContext">The http context value.</param>
    /// <returns>The operation result.</returns>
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
                Path = "/"
            });

        return sessionId;
    }
}
