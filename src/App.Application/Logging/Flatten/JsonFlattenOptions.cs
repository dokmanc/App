namespace App.Application.Logging.Flatten;

public sealed class JsonFlattenOptions
{
    public string Separator { get; init; } = ".";

    public IReadOnlyDictionary<string, string> ColumnNames { get; init; } =
        new Dictionary<string, string>();

    /// <summary>
    /// Column names listed here are written first, in this order, when they occur.
    /// Every other name follows, sorted.
    /// </summary>
    public IReadOnlyList<string> PreferredColumnOrder { get; init; } = [];
}
