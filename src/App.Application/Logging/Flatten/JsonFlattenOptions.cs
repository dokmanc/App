namespace App.Application.Logging.Flatten;

///
/// <summary>
/// Controls how nested JSON is converted into a flat set of column names and values.
/// </summary>
public sealed class JsonFlattenOptions
{
    /// <summary>
    /// Gets or initializes the separator used to join nested JSON path segments into one column name.
    /// For example, a property path like <c>user.address.city</c> is created when this is set to <c>.</c>.
    /// </summary>
    public string Separator { get; init; } = ".";

    /// <summary>
    /// Gets or initializes optional mapping from flattened JSON paths to output column names.
    /// For example, <c>user.name</c> may be displayed as <c>Name</c>.
    /// </summary>
    public IReadOnlyDictionary<string, string> ColumnNames { get; init; } =
        new Dictionary<string, string>();

    /// <summary>
    /// Gets or initializes the column names to write first, in the order they should appear.
    /// Every other name follows, sorted alphabetically.
    /// </summary>
    public IReadOnlyList<string> PreferredColumnOrder { get; init; } = new List<string>();
}
