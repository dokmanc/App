#pragma warning disable CA1068 // CancellationToken parameters must come last

using System.Data.Common;
using System.Runtime.CompilerServices;

namespace App.Infrastructure.Data;

/// <summary>
/// Executes commands while recording the log message and caller for that run.
/// </summary>
/// <remarks>
/// The execute methods receive compiler-supplied caller information through
/// <see cref="CallerMemberNameAttribute"/>, <see cref="CallerFilePathAttribute"/>,
/// and <see cref="CallerLineNumberAttribute"/>. Call sites leave those arguments unset.
/// </remarks>
internal static class CommandExtensions
{
    /// <summary>
    /// Executes a non-query command and records <paramref name="message"/> on that command.
    /// </summary>
    /// <param name="command">The <see cref="DbCommand"/> to execute.</param>
    /// <param name="message">The text stored with the SQL trace for this run.</param>
    /// <param name="cancellationToken">The token that cancels the execute.</param>
    /// <param name="redact">
    /// Parameter names whose values are omitted from the SQL trace.
    /// </param>
    /// <param name="callerMethod">The compiler-supplied calling method name.</param>
    /// <param name="callerFile">The compiler-supplied calling file path.</param>
    /// <param name="callerLine">The compiler-supplied calling line number.</param>
    /// <returns>The affected-row count returned by the database.</returns>
    public static Task<int> ExecuteNonQueryAsync(
        this DbCommand command,
        string message,
        CancellationToken cancellationToken = default,
        IEnumerable<string>? redact = null,
        [CallerMemberName] string? callerMethod = null,
        [CallerFilePath] string? callerFile = null,
        [CallerLineNumber] int callerLine = 0)
    {
        CallerInfo callerInfo = new(callerMethod, callerFile, callerLine);

        return Execute(command, message, redact, command.ExecuteNonQueryAsync, cancellationToken, callerInfo);
    }

    /// <summary>
    /// Executes a scalar command and records <paramref name="message"/> on that command.
    /// </summary>
    /// <param name="command">The <see cref="DbCommand"/> to execute.</param>
    /// <param name="message">The text stored with the SQL trace for this run.</param>
    /// <param name="cancellationToken">The token that cancels the execute.</param>
    /// <param name="redact">
    /// Parameter names whose values are omitted from the SQL trace.
    /// </param>
    /// <param name="callerMethod">The compiler-supplied calling method name.</param>
    /// <param name="callerFile">The compiler-supplied calling file path.</param>
    /// <param name="callerLine">The compiler-supplied calling line number.</param>
    /// <returns>The scalar value returned by the database.</returns>
    public static Task<object?> ExecuteScalarAsync(
        this DbCommand command,
        string message,
        CancellationToken cancellationToken = default,
        IEnumerable<string>? redact = null,
        [CallerMemberName] string? callerMethod = null,
        [CallerFilePath] string? callerFile = null,
        [CallerLineNumber] int callerLine = 0)
    {
        CallerInfo callerInfo = new(callerMethod, callerFile, callerLine);

        return Execute(command, message, redact, command.ExecuteScalarAsync, cancellationToken, callerInfo);
    }

    /// <summary>
    /// Executes a reader command and records <paramref name="message"/> on that command.
    /// </summary>
    /// <param name="command">The <see cref="DbCommand"/> to execute.</param>
    /// <param name="message">The text stored with the SQL trace for this run.</param>
    /// <param name="cancellationToken">The token that cancels the execute.</param>
    /// <param name="redact">
    /// Parameter names whose values are omitted from the SQL trace.
    /// </param>
    /// <param name="callerMethod">The compiler-supplied calling method name.</param>
    /// <param name="callerFile">The compiler-supplied calling file path.</param>
    /// <param name="callerLine">The compiler-supplied calling line number.</param>
    /// <returns>An open data reader for consuming command results.</returns>
    public static Task<DbDataReader> ExecuteReaderAsync(
        this DbCommand command,
        string message,
        CancellationToken cancellationToken = default,
        IEnumerable<string>? redact = null,
        [CallerMemberName] string? callerMethod = null,
        [CallerFilePath] string? callerFile = null,
        [CallerLineNumber] int callerLine = 0)
    {
        CallerInfo callerInfo = new(callerMethod, callerFile, callerLine);

        return Execute(command, message, redact, command.ExecuteReaderAsync, cancellationToken, callerInfo);
    }

    private static async Task<T> Execute<T>(
        DbCommand command,
        string message,
        IEnumerable<string>? redact,
        Func<CancellationToken, Task<T>> execute,
        CancellationToken cancellationToken,
        CallerInfo caller)
    {
        LoggingDbCommand? loggingDbCommand = command as LoggingDbCommand;
        loggingDbCommand?.SetLog(message, redact, caller.Method, caller.File, caller.Line);         // {NOTE} unfiled/936UECJz1PGDfDkS9kLyLi.md {EDIT} {DELETE}

        try
        {
            return await execute(cancellationToken);
        }
        finally
        {
            loggingDbCommand?.ClearLog();
        }
    }

    private readonly record struct CallerInfo(string? Method, string? File, int Line);
}

#pragma warning restore CA1068
