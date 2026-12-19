using System.Data.Common;

namespace App.Infrastructure.Data;

/// <summary>
/// Reads a column by name. A database null becomes a null return value.
/// </summary>
internal static class ReaderExtensions
{
    /// <summary>
    /// Gets a string column, or null when the database value is null.
    /// </summary>
    /// <returns>The string result.</returns>
    /// <param name="reader">The reader supplied to the operation.</param>
    /// <param name="column">The column supplied to the operation.</param>
    public static string? GetString(this DbDataReader reader, string column)
    {
        int ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    }

    /// <summary>
    /// Gets a value column, or null when the database value is null.
    /// </summary>
    /// <returns>The  result.</returns>
    /// <typeparam name="T">The type used for t.</typeparam>
    /// <param name="reader">The reader supplied to the operation.</param>
    /// <param name="column">The column supplied to the operation.</param>
    public static T? Get<T>(this DbDataReader reader, string column)
        where T : struct
    {
        int ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : reader.GetFieldValue<T>(ordinal);
    }
}
