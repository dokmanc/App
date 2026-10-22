namespace App.Application.Logging.Flatten;

///
/// <summary>
/// Controls how nested JSON is converted into a flat set of column names and values.
/// </summary>
public sealed class JsonFlattenOptions
{
    /// <summary>
    /// The separator used to join nested JSON path segments into one column name.
    /// For example, a property path like <c>user.address.city</c> is created when this is set to <c>.</c>.
    /// </summary>
    public string Separator { get; init; } = ".";

    /// <summary>
    /// Optional mapping from flattened JSON paths to output column names.
    /// For example, <c>user.name</c> may be displayed as <c>Name</c>.
    /// </summary>
    public IReadOnlyDictionary<string, string> ColumnNames { get; init; } =
        new Dictionary<string, string>();

    /// <summary>
    /// Column names listed here are written first, in this order, when they occur.
    /// Every other name follows, sorted alphabetically.
    /// </summary>
    public IReadOnlyList<string> PreferredColumnOrder { get; init; } = new List<string>();
}
