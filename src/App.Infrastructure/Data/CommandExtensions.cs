using System.Data;
using System.Data.Common;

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
        IEnumerable<string>? redact = null)
    {
        return Execute(command, message, redact, command.ExecuteNonQueryAsync, cancellationToken);
    }

    /// <summary>
    /// Executes a scalar command and records <paramref name="message"/> on that command.
    /// </summary>
    public static Task<object?> ExecuteScalarAsync(
        this DbCommand command,
        string message,
        CancellationToken cancellationToken = default,
        IEnumerable<string>? redact = null)
    {
        return Execute(command, message, redact, command.ExecuteScalarAsync, cancellationToken);
    }

    /// <summary>
    /// Executes a reader command and records <paramref name="message"/> on that command.
    /// </summary>
    public static Task<DbDataReader> ExecuteReaderAsync(
        this DbCommand command,
        string message,
        CancellationToken cancellationToken = default,
        IEnumerable<string>? redact = null)
    {
        return Execute(command, message, redact, command.ExecuteReaderAsync, cancellationToken);
    }

    private static async Task<T> Execute<T>(
        DbCommand command,
        string message,
        IEnumerable<string>? redact,
        Func<CancellationToken, Task<T>> execute,
        CancellationToken cancellationToken)
    {
        LoggingDbCommand? logging = command as LoggingDbCommand;
        logging?.SetLog(message, redact);

        try
        {
            return await execute(cancellationToken);
        }
        finally
        {
            logging?.ClearLog();
        }
    }
}
