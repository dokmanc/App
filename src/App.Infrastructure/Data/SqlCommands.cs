using System.Data;
using System.Runtime.CompilerServices;
using Dapper;

namespace App.Infrastructure.Data;

/// <summary>
/// Dapper calls that can name the SQL they run. The name replaces "Executed SQL"
/// when the logging level is Verbose.
/// </summary>
internal static class SqlCommands
{
    /// <summary>
    /// Executes a scalar command and records <paramref name="message"/> as the log line.
    /// </summary>
    public static Task<T> ExecuteScalarAsync<T>(
        this IDbConnection connection,
        CommandDefinition commandDefinition,
        string? message,
        IEnumerable<string>? redact = null,
        [CallerMemberName] string? callerMethod = null,
        [CallerFilePath] string? callerFile = null,
        [CallerLineNumber] int callerLine = 0) =>
        Run(
            message,
            callerMethod,
            callerFile,
            callerLine,
            async () => (await connection.ExecuteScalarAsync<T>(commandDefinition))!,
            redact);

    /// <summary>
    /// Executes a non-query command and records <paramref name="message"/> as the log line.
    /// </summary>
    public static Task<int> ExecuteAsync(
        this IDbConnection connection,
        CommandDefinition command,
        string? message,
        IEnumerable<string>? redact = null,
        [CallerMemberName] string? callerMethod = null,
        [CallerFilePath] string? callerFile = null,
        [CallerLineNumber] int callerLine = 0) =>
        Run(
            message,
            callerMethod,
            callerFile,
            callerLine,
            () => connection.ExecuteAsync(command),
            redact);

    /// <summary>
    /// Queries rows and records <paramref name="message"/> as the log line.
    /// </summary>
    public static Task<IEnumerable<T>> QueryAsync<T>(
        this IDbConnection connection,
        CommandDefinition command,
        string? message,
        IEnumerable<string>? redact = null,
        [CallerMemberName] string? callerMethod = null,
        [CallerFilePath] string? callerFile = null,
        [CallerLineNumber] int callerLine = 0) =>
        Run(
            message,
            callerMethod,
            callerFile,
            callerLine,
            () => connection.QueryAsync<T>(command),
            redact);

    /// <summary>
    /// Queries the first row, or the default value, and records <paramref name="message"/> as the log line.
    /// </summary>
    public static Task<T?> QueryFirstOrDefaultAsync<T>(
        this IDbConnection connection,
        CommandDefinition command,
        string? message,
        IEnumerable<string>? redact = null,
        [CallerMemberName] string? callerMethod = null,
        [CallerFilePath] string? callerFile = null,
        [CallerLineNumber] int callerLine = 0) =>
        Run(
            message,
            callerMethod,
            callerFile,
            callerLine,
            () => connection.QueryFirstOrDefaultAsync<T>(command),
            redact);

    private static async Task<T> Run<T>(
        string? message,
        string? callerMethod,
        string? callerFile,
        int callerLine,
        Func<Task<T>> execute,
        IEnumerable<string>? redact = null)
    {
        using (SqlLog.Describe(message, callerMethod ?? string.Empty, callerFile ?? string.Empty, callerLine, redact))
        {
            return await execute();
        }
    }
}
