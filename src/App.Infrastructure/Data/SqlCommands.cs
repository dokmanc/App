using System.Data;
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
    public static async Task<T> ExecuteScalarAsync<T>(
        this IDbConnection connection,
        CommandDefinition command,
        string? message)
    {
        using (SqlLog.Describe(message))
        {
            return (await connection.ExecuteScalarAsync<T>(command))!;
        }
    }

    /// <summary>
    /// Executes a non-query command and records <paramref name="message"/> as the log line.
    /// </summary>
    public static async Task<int> ExecuteAsync(
        this IDbConnection connection,
        CommandDefinition command,
        string? message)
    {
        using (SqlLog.Describe(message))
        {
            return await connection.ExecuteAsync(command);
        }
    }

    /// <summary>
    /// Queries rows and records <paramref name="message"/> as the log line.
    /// </summary>
    public static async Task<IEnumerable<T>> QueryAsync<T>(
        this IDbConnection connection,
        CommandDefinition command,
        string? message)
    {
        using (SqlLog.Describe(message))
        {
            return await connection.QueryAsync<T>(command);
        }
    }

    /// <summary>
    /// Queries the first row, or the default value, and records <paramref name="message"/> as the log line.
    /// </summary>
    public static async Task<T?> QueryFirstOrDefaultAsync<T>(
        this IDbConnection connection,
        CommandDefinition command,
        string? message)
    {
        using (SqlLog.Describe(message))
        {
            return await connection.QueryFirstOrDefaultAsync<T>(command);
        }
    }
}
