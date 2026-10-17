using Serilog.Context;

namespace App.Web.Logging;

/// <summary>
/// Pushes RequestId (this HTTP request) and SessionId (this browser, 31 days)
/// into Serilog LogContext so SQL traces pick them up.
/// </summary>
internal static class LogCorrelation
{
    public const string SessionCookieName = ".App.SessionId";

    private static readonly TimeSpan sessionLifetime = TimeSpan.FromDays(31);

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
