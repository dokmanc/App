using System.Data.Common;
using System.Runtime.CompilerServices;

namespace App.Infrastructure.Data;

/// <summary>
/// Executes commands while recording the log message and caller for that run.
/// </summary>
internal static class CommandExtensions
{
    /// <summary>
    /// Executes a non-query command and records <paramref name="message"/> on that command.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="command">The command supplied to the operation.</param>
    /// <param name="message">The message supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <param name="redact">The redact supplied to the operation.</param>
    /// <param name="callerMethod">The caller method supplied to the operation.</param>
    /// <param name="callerFile">The caller file supplied to the operation.</param>
    /// <param name="callerLine">The caller line supplied to the operation.</param>
    public static Task<int> ExecuteNonQueryAsync(
        this DbCommand command,
        string message,
        CancellationToken cancellationToken = default,
        IEnumerable<string>? redact = null,
        [CallerMemberName] string? callerMethod = null,
        [CallerFilePath] string? callerFile = null,
        [CallerLineNumber] int callerLine = 0)
    {
        return Execute(
            command,
            message,
            redact,
            command.ExecuteNonQueryAsync,
            cancellationToken,
            callerMethod,
            callerFile,
            callerLine);
    }

    /// <summary>
    /// Executes a scalar command and records <paramref name="message"/> on that command.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="command">The command supplied to the operation.</param>
    /// <param name="message">The message supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <param name="redact">The redact supplied to the operation.</param>
    /// <param name="callerMethod">The caller method supplied to the operation.</param>
    /// <param name="callerFile">The caller file supplied to the operation.</param>
    /// <param name="callerLine">The caller line supplied to the operation.</param>
    public static Task<object?> ExecuteScalarAsync(
        this DbCommand command,
        string message,
        CancellationToken cancellationToken = default,
        IEnumerable<string>? redact = null,
        [CallerMemberName] string? callerMethod = null,
        [CallerFilePath] string? callerFile = null,
        [CallerLineNumber] int callerLine = 0)
    {
        return Execute(
            command,
            message,
            redact,
            command.ExecuteScalarAsync,
            cancellationToken,
            callerMethod,
            callerFile,
            callerLine);
    }

    /// <summary>
    /// Executes a reader command and records <paramref name="message"/> on that command.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="command">The command supplied to the operation.</param>
    /// <param name="message">The message supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <param name="redact">The redact supplied to the operation.</param>
    /// <param name="callerMethod">The caller method supplied to the operation.</param>
    /// <param name="callerFile">The caller file supplied to the operation.</param>
    /// <param name="callerLine">The caller line supplied to the operation.</param>
    public static Task<DbDataReader> ExecuteReaderAsync(
        this DbCommand command,
        string message,
        CancellationToken cancellationToken = default,
        IEnumerable<string>? redact = null,
        [CallerMemberName] string? callerMethod = null,
        [CallerFilePath] string? callerFile = null,
        [CallerLineNumber] int callerLine = 0)
    {
        return Execute(
            command,
            message,
            redact,
            command.ExecuteReaderAsync,
            cancellationToken,
            callerMethod,
            callerFile,
            callerLine);
    }

    private static async Task<T> Execute<T>(
        DbCommand command,
        string message,
        IEnumerable<string>? redact,
        Func<CancellationToken, Task<T>> execute,
        CancellationToken cancellationToken,
        string? callerMethod,
        string? callerFile,
        int callerLine)
    {
        LoggingDbCommand? loggingDbCommand = command as LoggingDbCommand;
        loggingDbCommand?.SetLog(message, redact, callerMethod, callerFile, callerLine);         // {NOTE} unfiled/936UECJz1PGDfDkS9kLyLi.md {EDIT} {DELETE}

        try
        {
            return await execute(cancellationToken);
        }
        finally
        {
            loggingDbCommand?.ClearLog();
        }
    }
}
