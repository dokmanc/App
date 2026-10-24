using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;
using App.Application.Abstractions;
using App.Application.Logging;
using App.Application.Logging.Flatten;

namespace App.Infrastructure.Logging;

/// <summary>
/// Reads structured JSON log files from disk and transforms entries into application log-view DTOs.
/// </summary>
public sealed class JsonLogReader : ILogReader
{
    private readonly LogFileOptions options;

    /// <summary>
    /// Initializes a new instance of the <see cref="JsonLogReader"/> class.
    /// </summary>
    public JsonLogReader(IOptions<LogFileOptions> options)
    {
        this.options = options.Value;
    }

    /// <summary>     /// Executes list files.     /// </summary>
    public IReadOnlyList<LogFileDto> ListFiles()
    {
        if (!Directory.Exists(this.options.Directory))
        {
            return [];
        }

        List<LogFileDto> files = new();

        foreach (string path in Directory.EnumerateFiles(this.options.Directory, "*" + LogFileNames.LogFileSuffix))
        {
            string fileName = Path.GetFileName(path);

            if (!LogFileNames.TryParse(fileName, out LogFileStamp stamp))
            {
                continue;
            }

            files.Add(new LogFileDto(
                stamp.CreatedLocal,
                stamp.Sequence,
                stamp.FileName));
        }

        return files
            .OrderByDescending(file => file.CreatedLocal)
            .ThenByDescending(file => file.Sequence)
            .ThenByDescending(file => file.FileName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>     /// Executes read async.     /// </summary>
    public async Task<IReadOnlyList<LogEntryDto>> ReadAsync(string fileName, CancellationToken cancellationToken = default)
    {
        fileName = Path.GetFileName(fileName);

        string path = Path.Combine(this.options.Directory, fileName);

        if (!File.Exists(path))
        {
            return [];
        }

        List<LogEntryDto> entries = new();

        await using FileStream stream = new(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite);
            
        using StreamReader reader = new(stream);

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string? line = await reader.ReadLineAsync(cancellationToken);

            if (line is null)
            {
                break;
            }

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            JsonDocument document;

            try
            {
                document = JsonDocument.Parse(line);
            }
            catch (JsonException)
            {
                continue;
            }

            using (document)
            {
                if (TryMap(document.RootElement, out LogEntryDto? entry))
                {
                    entries.Add(entry);
                }
            }
        }

        return entries;
    }

    /// <summary>
    /// Attempts to map.
    /// </summary>
    /// <param name="root">The root value.</param>
    /// <param name="entry">The entry value.</param>
    /// <returns>The operation result.</returns>
    private static bool TryMap(JsonElement root, out LogEntryDto entry)
    {
        entry = null!;

        if (root.ValueKind != JsonValueKind.Object ||
            !TryReadTimestamp(root, out DateTimeOffset timestamp))
        {
            return false;
        }

        JsonElement properties = root.TryGetProperty("Properties", out JsonElement bag) && bag.ValueKind == JsonValueKind.Object
            ? bag
            : default;

        entry = new LogEntryDto(
            timestamp,
            ReadString(root, "Level") ?? string.Empty,
            ReadString(root, "RenderedMessage") ?? ReadString(root, "MessageTemplate") ?? string.Empty,
            ReadString(root, "Exception"),
            ReadString(properties, "SourceContext"),
            ReadString(properties, "Sql"),
            ReadDouble(properties, "ElapsedSeconds"),
            ReadString(properties, "Parameters"),
            ReadString(properties, "CallerMethod"),
            ReadString(properties, "CallerFile"),
            ReadInt32(properties, "CallerLine"),
            ReadString(properties, "RequestId"),
            ReadString(properties, "SessionId"),
            ReadString(properties, "Commit"),
            ReadExtras(root));

        return true;
    }

    /// <summary>     /// Executes read extras.     /// </summary>
    private static IReadOnlyDictionary<string, string> ReadExtras(JsonElement root)
    {
        Dictionary<string, string> flat = JsonFlattener.Flatten(root, SerilogLogColumns.Page);
        SortedDictionary<string, string> extras = new(StringComparer.Ordinal);

        foreach (KeyValuePair<string, string> pair in flat)
        {
            if (SerilogLogColumns.ShownOnLogsPage.Contains(pair.Key) || string.IsNullOrWhiteSpace(pair.Value))
            {
                continue;
            }

            extras[pair.Key] = pair.Value;
        }

        return extras;
    }

    /// <summary>
    /// Attempts to read timestamp.
    /// </summary>
    /// <param name="root">The root value.</param>
    /// <param name="timestamp">The timestamp value.</param>
    /// <returns>The operation result.</returns>
    private static bool TryReadTimestamp(JsonElement root, out DateTimeOffset timestamp)
    {
        timestamp = default;

        return root.TryGetProperty("Timestamp", out JsonElement value) &&
            value.ValueKind == JsonValueKind.String &&
            DateTimeOffset.TryParse(
                value.GetString(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out timestamp);
    }

    /// <summary>
    /// Reads string.
    /// </summary>
    /// <param name="owner">The owner value.</param>
    /// <param name="name">The name value.</param>
    /// <returns>The operation result.</returns>
    private static string? ReadString(JsonElement owner, string name)
    {
        if (!TryGetProperty(owner, name, out JsonElement value))
        {
            return null;
        }

        string? text = value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Number or JsonValueKind.Object or JsonValueKind.Array => value.GetRawText(),
            _ => null
        };

        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    /// <summary>
    /// Reads double.
    /// </summary>
    /// <param name="owner">The owner value.</param>
    /// <param name="name">The name value.</param>
    /// <returns>The operation result.</returns>
    private static double? ReadDouble(JsonElement owner, string name)
    {
        if (!TryGetProperty(owner, name, out JsonElement value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out double number))
        {
            return number;
        }

        if (value.ValueKind == JsonValueKind.String &&
            double.TryParse(value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out number))
        {
            return number;
        }

        return null;
    }

    /// <summary>
    /// Reads int 32.
    /// </summary>
    /// <param name="owner">The owner value.</param>
    /// <param name="name">The name value.</param>
    /// <returns>The operation result.</returns>
    private static int? ReadInt32(JsonElement owner, string name)
    {
        if (!TryGetProperty(owner, name, out JsonElement value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number))
        {
            return number;
        }

        if (value.ValueKind == JsonValueKind.String &&
            int.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
        {
            return number;
        }

        return null;
    }

    /// <summary>
    /// Attempts to get property.
    /// </summary>
    /// <param name="owner">The owner value.</param>
    /// <param name="name">The name value.</param>
    /// <param name="value">The value value.</param>
    /// <returns>The operation result.</returns>
    private static bool TryGetProperty(JsonElement owner, string name, out JsonElement value)
    {
        if (owner.ValueKind == JsonValueKind.Object &&
            owner.TryGetProperty(name, out value) &&
            value.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined)
        {
            return true;
        }

        value = default;
        return false;
    }
}
