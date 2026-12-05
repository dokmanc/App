using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace App.Infrastructure.Data;

/// <summary>
/// Plain ADO calls that record the same log message and call site as <see cref="SqlCommands"/>.
/// </summary>
internal static class AdoCommands
{
    /// <summary>
    /// Executes a scalar command and records <paramref name="message"/> as the log line.
    /// </summary>
    public static async Task<T> ExecuteScalarAsync<T>(
        this IDbConnection connection,
        string commandText,
        string? message,
        CancellationToken cancellationToken = default,
        Action<DbCommand>? configure = null,
        IEnumerable<string>? redact = null,
        [CallerMemberName] string? callerMethod = null,
        [CallerFilePath] string? callerFile = null,
        [CallerLineNumber] int callerLine = 0)
    {
        using (SqlLog.Describe(message, callerMethod ?? string.Empty, callerFile ?? string.Empty, callerLine, redact))
        {
            using DbCommand command = ((DbConnection)connection).CreateCommand();
            command.CommandText = commandText;
            configure?.Invoke(command);
            object? value = await command.ExecuteScalarAsync(cancellationToken);
            return value is T typed
                ? typed
                : (T)Convert.ChangeType(value, typeof(T), CultureInfo.InvariantCulture)!;
        }
    }
}
