using System.Data.Common;

namespace App.Infrastructure.Data;

/// <summary>
/// Reads the current row of a result by column name. Each name is resolved once
/// for the lifetime of the reader and then reused by ordinal.
/// </summary>
internal sealed class SqlRow
{
    private readonly DbDataReader reader;
    private readonly Dictionary<string, int> ordinals = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Initializes a new instance of the <see cref="SqlRow"/> class.
    /// </summary>
    public SqlRow(DbDataReader reader)
    {
        this.reader = reader;
    }

    /// <summary>
    /// Gets a string column, or null when the database value is null.
    /// </summary>
    public string? GetString(string column)
    {
        int ordinal = this.Ordinal(column);
        return this.reader.IsDBNull(ordinal) ? null : this.reader.GetString(ordinal);
    }

    /// <summary>
    /// Gets a value column, or null when the database value is null.
    /// </summary>
    public T? Get<T>(string column)
        where T : struct
    {
        int ordinal = this.Ordinal(column);
        return this.reader.IsDBNull(ordinal) ? null : this.reader.GetFieldValue<T>(ordinal);
    }

    private int Ordinal(string column)
    {
        if (this.ordinals.TryGetValue(column, out int ordinal))
        {
            return ordinal;
        }

        ordinal = FindOrdinal(this.reader, column);
        this.ordinals.Add(column, ordinal);
        return ordinal;
    }

    /// <summary>
    /// Resolves a column through the provider. A second lookup uses the uppercase
    /// name because Oracle folds an unquoted alias such as Name to NAME.
    /// </summary>
    private static int FindOrdinal(DbDataReader reader, string column)
    {
        try
        {
            return reader.GetOrdinal(column);
        }
        catch (IndexOutOfRangeException) when (column.Any(char.IsLower))
        {
            return reader.GetOrdinal(column.ToUpperInvariant());
        }
    }
}
