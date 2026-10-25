using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;

namespace App.Application.Logging;

/// <summary>
/// Adds convenience logging helpers that capture caller metadata for easier diagnostics.
/// </summary>
public static class LoggerExtensions
{
    /// <summary>
    /// Writes a log entry enriched with caller metadata.
    /// </summary>
    /// <param name="logger">Logger used to emit diagnostic events.</param>
    /// <param name="message">The message parameter.</param>
    /// <param name="callerMethod">The caller method parameter.</param>
    /// <param name="callerFile">The caller file parameter.</param>
    /// <param name="callerLine">The caller line parameter.</param>
    public static void LogHere(
        this ILogger logger,
        string message,
        [CallerMemberName] string? callerMethod = null,
        [CallerFilePath] string? callerFile = null,
        [CallerLineNumber] int callerLine = 0)
    {
        Write(logger, exception: null, message, callerMethod, callerFile, callerLine);
    }

    /// <summary>
    /// Writes a log entry enriched with caller metadata.
    /// </summary>
    /// <param name="logger">Logger used to emit diagnostic events.</param>
    /// <param name="exception">Exception associated with the operation, when available.</param>
    /// <param name="message">The message parameter.</param>
    /// <param name="callerMethod">The caller method parameter.</param>
    /// <param name="callerFile">The caller file parameter.</param>
    /// <param name="callerLine">The caller line parameter.</param>
    public static void LogHere(
        this ILogger logger,
        Exception? exception,
        string message,
        [CallerMemberName] string? callerMethod = null,
        [CallerFilePath] string? callerFile = null,
        [CallerLineNumber] int callerLine = 0)
    {
        Write(logger, exception, message, callerMethod, callerFile, callerLine);
    }

    /// <summary>
    /// Writes a fallback log entry describing the sink failure.
    /// </summary>
    /// <param name="logger">Logger used to emit diagnostic events.</param>
    /// <param name="exception">Exception associated with the operation, when available.</param>
    /// <param name="message">The message parameter.</param>
    /// <param name="callerMethod">The caller method parameter.</param>
    /// <param name="callerFile">The caller file parameter.</param>
    /// <param name="callerLine">The caller line parameter.</param>
    private static void Write(
        ILogger logger,
        Exception? exception,
        string message,
        string? callerMethod,
        string? callerFile,
        int callerLine)
    {
        if (!logger.IsEnabled(LogLevel.Debug))
        {
            return;
        }

        List<KeyValuePair<string, object>> state = new()
        {
            new("CallerMethod", callerMethod ?? string.Empty),
            new("CallerFile", CallerFile.Relativize(callerFile)),
            new("CallerLine", callerLine)
        };

        using (logger.BeginScope(state))
        {
            logger.Log(LogLevel.Debug, exception, "{Message}", message);
        }
    }
}
