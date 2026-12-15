using System.Data;
using System.Data.Common;
using System.Runtime.CompilerServices;

namespace App.Infrastructure.Data;

/// <summary>
/// Adds a named, typed parameter to a command. A null value is sent as a database null.
/// </summary>
internal static class CommandExtensions
{
    /// <summary>
    /// Adds one bound parameter to <paramref name="command"/>.
    /// </summary>
    public static void AddParameter(this DbCommand command, string name, object? value, DbType type)
    {
        DbParameter parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.DbType = type;
        parameter.Value = value ?? DBNull.Value;
        command.Parameters.Add(parameter);
    }

    /// <summary>
    /// Executes a non-query command and records <paramref name="message"/> on that command.
    /// </summary>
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
