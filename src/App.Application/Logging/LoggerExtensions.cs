using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;

namespace App.Application.Logging;

public static class LoggerExtensions
{
    public static void LogHere(
        this ILogger logger,
        string message,
        [CallerMemberName] string? callerMethod = null,
        [CallerFilePath] string? callerFile = null,
        [CallerLineNumber] int callerLine = 0)
    {
        Write(logger, exception: null, message, callerMethod, callerFile, callerLine);
    }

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

        var state = new List<KeyValuePair<string, object>>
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
