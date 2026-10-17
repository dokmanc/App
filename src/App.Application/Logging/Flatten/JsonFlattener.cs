using System.Globalization;
using System.Text.Json;

namespace App.Application.Logging.Flatten;

public static class JsonFlattener
{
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

    private static string Join(string? prefix, string segment, string separator) =>
        prefix is null ? segment : prefix + separator + segment;

    private static string ColumnName(string path, JsonFlattenOptions options) =>
        options.ColumnNames.TryGetValue(path, out string? mapped) ? mapped : path;

    private static string LeafText(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Null or JsonValueKind.Undefined => string.Empty,
        JsonValueKind.String => element.GetString() ?? string.Empty,
        _ => element.GetRawText()
    };
}
