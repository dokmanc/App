using System.Globalization;
using System.Text.Json;

namespace App.Application.Logging.Flatten;

/// <summary>
/// Converts hierarchical JSON payloads into flat key/value pairs so records can be exported or filtered by column.
/// </summary>
public static class JsonFlattener
{
    /// <summary>
    /// Flattens a JSON element into a dictionary of key-value pairs. Flattening takes a hierarchical object like <c>{
    /// "user": { "name": "Alice", "address": { "city": "Paris"}} }</c> and produces entries such as <c>user.name =
    /// "Alice"</c> and <c>user.address.city = "Paris"</c>. This is useful when exporting JSON payloads to CSV, tables,
    /// or log columns that require a single level of keys.
    /// </summary>
    /// <param name="element">The JSON element to flatten.</param>
    /// <param name="options">Options to control the flattening behavior.</param>
    /// <returns>A dictionary containing the flattened key-value pairs.</returns>
    public static Dictionary<string, string> Flatten(JsonElement element, JsonFlattenOptions? options = null)
    {
        options ??= new JsonFlattenOptions();

        if (string.IsNullOrEmpty(options.Separator))
        {
            throw new ArgumentException("Separator is required.", nameof(options));
        }
        
        Dictionary<string, string> leaves = new(StringComparer.Ordinal);
        Walk(element, prefix: null, options, leaves);
        return leaves;
    }

    /// <summary>
    /// Executes walk.
    /// </summary>
    /// <param name="element">The element value.</param>
    /// <param name="prefix">The prefix value.</param>
    /// <param name="options">The options value.</param>
    /// <param name="leaves">The leaves value.</param>
    private static void Walk(
        JsonElement element,
        string? prefix,
        JsonFlattenOptions options,
        Dictionary<string, string> leaves)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (JsonProperty property in element.EnumerateObject())
                {
                    Walk(property.Value, Join(prefix, property.Name, options.Separator), options, leaves);
                }

                break;

            case JsonValueKind.Array:
                int index = 0;

                foreach (JsonElement item in element.EnumerateArray())
                {
                    Walk(
                        item,
                        Join(prefix, index.ToString(CultureInfo.InvariantCulture), options.Separator),
                        options,
                        leaves);
                    index++;
                }

                break;

            default:
                if (prefix is null)
                {
                    return;
                }

                leaves[ColumnName(prefix, options)] = LeafText(element);
                break;
        }
    }

    /// <summary>
    /// Executes join.
    /// </summary>
    /// <param name="prefix">The prefix value.</param>
    /// <param name="segment">The segment value.</param>
    /// <param name="separator">The separator value.</param>
    /// <returns>The computed result.</returns>
    private static string Join(string? prefix, string segment, string separator) =>
        prefix is null ? segment : prefix + separator + segment;

    /// <summary>
    /// Executes columnname.
    /// </summary>
    /// <param name="path">The path value.</param>
    /// <param name="options">The options value.</param>
    /// <returns>The computed result.</returns>
    private static string ColumnName(string path, JsonFlattenOptions options) =>
        options.ColumnNames.TryGetValue(path, out string? mapped) ? mapped : path;

    /// <summary>
    /// Executes leaftext.
    /// </summary>
    /// <param name="element">The element value.</param>
    /// <returns>The computed result.</returns>
    private static string LeafText(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Null or JsonValueKind.Undefined => string.Empty,
        JsonValueKind.String => element.GetString() ?? string.Empty,
        _ => element.GetRawText()
    };
}
