using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;

namespace App.Application.Logging;

/// <summary>
/// Adds convenience logging helpers that capture caller metadata for easier diagnostics.
/// </summary>
public static class LoggerExtensions
{
    /// <summary>
    /// Writes a debug log entry. <paramref name="message"/> is a template, and
    /// <paramref name="args"/> fill its holes the same way <c>LogInformation</c> does.
    /// </summary>
    /// <param name="logger">Logger used to emit diagnostic events.</param>
    /// <param name="message">Message template, for example <c>"Ready at {time}"</c>.</param>
    /// <param name="args">Values for the holes in <paramref name="message"/>, in order.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void LogHere(
        this ILogger logger,
        string message,
        params object?[] args)
    {
        Write(logger, exception: null, message, args, new StackFrame(1, true));
    }

    /// <summary>
    /// Writes a debug log entry for an exception. <paramref name="message"/> is a template, and
    /// <paramref name="args"/> fill its holes the same way <c>LogInformation</c> does.
    /// </summary>
    /// <param name="logger">Logger used to emit diagnostic events.</param>
    /// <param name="exception">Exception associated with the operation, when available.</param>
    /// <param name="message">Message template, for example <c>"Ready at {time}"</c>.</param>
    /// <param name="args">Values for the holes in <paramref name="message"/>, in order.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void LogHere(
        this ILogger logger,
        Exception? exception,
        string message,
        params object?[] args)
    {
        Write(logger, exception, message, args, new StackFrame(1, true));
    }

    /// <summary>
    /// Writes a debug log entry for a caller frame captured earlier.
    /// <paramref name="message"/> is a template, and <paramref name="args"/> fill its holes.
    /// </summary>
    /// <param name="logger">Logger used to emit diagnostic events.</param>
    /// <param name="caller">
    /// The <see cref="StackFrame"/> recorded when the timed operation started.
    /// </param>
    /// <param name="message">Message template, for example <c>"Ready at {time}"</c>.</param>
    /// <param name="args">Values for the holes in <paramref name="message"/>, in order.</param>
    internal static void LogHere(
        this ILogger logger,
        StackFrame caller,
        string message,
        params object?[] args)
    {
        Write(logger, exception: null, message, args, caller);
    }

    private static void Write(
        ILogger logger,
        Exception? exception,
        string message,
        object?[] args,
        StackFrame caller)
    {
        if (!logger.IsEnabled(LogLevel.Debug))
        {
            return;
        }

        List<KeyValuePair<string, object>> state =
        [
            new("CallerMethod", CallerMethodName(caller.GetMethod())),
            new("CallerFile", CallerFile.Relativize(caller.GetFileName())),
            new("CallerLine", caller.GetFileLineNumber())
        ];

        using (logger.BeginScope(state))
        {
            logger.Log(LogLevel.Debug, exception, message, args);
        }
    }

    /// <summary>
    /// Returns the source method name. Async calls show the method the developer wrote,
    /// not the compiler-generated MoveNext.
    /// </summary>
    private static string CallerMethodName(MethodBase? method)
    {
        if (method is null)
        {
            return string.Empty;
        }

        string? generated = method.DeclaringType?.Name;

        if (generated is not null && generated.StartsWith('<'))
        {
            int end = generated.IndexOf('>');

            if (end > 1)
            {
                return generated[1..end];
            }
        }

        return method.Name;
    }
}
