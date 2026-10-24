using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;

namespace App.Application.Logging;

/// <summary>
/// Adds convenience logging helpers that capture caller metadata for easier diagnostics.
/// </summary>
public static class LoggerExtensions
{
    /// <summary>
    /// Executes log here.
    /// </summary>
    /// <param name="logger">The logger value.</param>
    /// <param name="message">The message value.</param>
    /// <param name="callerMethod">The caller method value.</param>
    /// <param name="callerFile">The caller file value.</param>
    /// <param name="callerLine">The caller line value.</param>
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
    /// Executes log here.
    /// </summary>
    /// <param name="logger">The logger value.</param>
    /// <param name="exception">The exception value.</param>
    /// <param name="message">The message value.</param>
    /// <param name="callerMethod">The caller method value.</param>
    /// <param name="callerFile">The caller file value.</param>
    /// <param name="callerLine">The caller line value.</param>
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
    /// Executes write.
    /// </summary>
    /// <param name="logger">The logger value.</param>
    /// <param name="exception">The exception value.</param>
    /// <param name="message">The message value.</param>
    /// <param name="callerMethod">The caller method value.</param>
    /// <param name="callerFile">The caller file value.</param>
    /// <param name="callerLine">The caller line value.</param>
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
