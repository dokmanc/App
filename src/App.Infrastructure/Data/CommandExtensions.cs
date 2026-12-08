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
}
