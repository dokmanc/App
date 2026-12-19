using System.Globalization;
using System.Text.Json;
using App.Application.Abstractions;
using App.Application.Logging;
using App.Application.Logging.Flatten;
using Microsoft.Extensions.Options;

namespace App.Infrastructure.Logging;

/// <summary>
/// Reads structured JSON log files from disk and transforms entries into application log-view DTOs.
/// </summary>
public sealed class JsonLogReader : ILogReader
{
    private static readonly HashSet<string> claimedProperties = new(StringComparer.Ordinal)
    {
        "SourceContext",
        "Commit",
        "Database",
        "Sql",
        "ElapsedSeconds",
        "Parameters",
        "CallerMethod",
        "CallerFile",
        "CallerLine",
        "SessionId",
        "ConnectionId",
        "RequestId",
        "TraceId",
        "SpanId",
        "ActionId",
        "ActionName",
        "RequestPath",
        "State",
    };

    private readonly LogFileOptions options;

    /// <summary>
    /// Initializes a new instance of the <see cref="JsonLogReader"/> class.
    /// </summary>
    /// <param name="options">The options supplied to the operation.</param>
    public JsonLogReader(IOptions<LogFileOptions> options)
    {
        this.options = options.Value;
    }

    /// <summary>
    /// Lists parseable log files and returns metadata used by the log viewer.
    /// </summary>
    /// <returns>The files result.</returns>
    public IReadOnlyList<LogFileDto> ListFiles()
    {
        if (!Directory.Exists(this.options.Directory))
        {
            return [];
        }

        List<LogFileDto> files = [];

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
            .ToList()
            .AsReadOnly();
    }

    /// <summary>
    /// Reads log entries from a file and maps them into application DTOs.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="fileName">Name of the file to read or process.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task<IReadOnlyList<LogEntryDto>> ReadAsync(string fileName, CancellationToken cancellationToken = default)
    {
        fileName = Path.GetFileName(fileName);

        string path = Path.Combine(this.options.Directory, fileName);

        if (!File.Exists(path))
        {
            return [];
        }

        List<LogEntryDto> entries = [];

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
                if (TryMap(document.RootElement, out LogEntryDto entry))
                {
                    entries.Add(entry);
                }
            }
        }

        return entries;
    }

    /// <summary>
    /// Attempts to map and reports success without throwing for expected miss paths.
    /// </summary>
    /// <param name="root">The root supplied to the operation.</param>
    /// <param name="entry">The entry supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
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

        string? sql = ReadString(properties, "Sql");
        string? database = ReadString(properties, "Database");
        double? elapsedSeconds = ReadDouble(properties, "ElapsedSeconds");
        string? parameters = ReadString(properties, "Parameters");

        SqlDetail? sqlDetail = sql is null && database is null && elapsedSeconds is null && parameters is null
            ? null
            : new SqlDetail(sql, elapsedSeconds, parameters, database);

        string? callerFile = ReadString(properties, "CallerFile");
        string? callerMethod = ReadString(properties, "CallerMethod");
        int? callerLine = ReadInt32(properties, "CallerLine");

        CallerDetail? caller = callerMethod is null && callerFile is null && callerLine is null
            ? null
            : new CallerDetail(callerFile, callerMethod, callerLine);

        LogSeverity level = Enum.TryParse(ReadString(root, "Level"), ignoreCase: true, out LogSeverity parsed) && Enum.IsDefined(parsed)
            ? parsed
            : LogSeverity.Verbose;

        entry = new LogEntryDto(
            timestamp,
            level,
            ReadString(root, "RenderedMessage") ?? ReadString(root, "MessageTemplate") ?? string.Empty,
            ReadString(root, "Exception"),
            ReadString(properties, "SourceContext"),
            ReadString(properties, "Commit"),
            sqlDetail,
            caller,
            new RequestScope(
                ReadString(properties, "SessionId"),
                ReadString(properties, "ConnectionId"),
                ReadString(properties, "RequestId"),
                ReadString(properties, "TraceId") ?? ReadString(root, "TraceId"),
                ReadString(properties, "SpanId") ?? ReadString(root, "SpanId")),
            new RequestRoute(
                ReadString(properties, "ActionId"),
                ReadString(properties, "ActionName"),
                ReadString(properties, "RequestPath")),
            ReadExtras(properties));

        return true;
    }

    /// <summary>
    /// Copies Serilog properties the page does not name into a short-name dictionary.
    /// </summary>
    private static IReadOnlyDictionary<string, string> ReadExtras(JsonElement properties)
    {
        SortedDictionary<string, string> extras = new(StringComparer.Ordinal);

        if (properties.ValueKind != JsonValueKind.Object)
        {
            return extras;
        }

        Dictionary<string, string> flat = JsonFlattener.Flatten(properties);

        foreach (KeyValuePair<string, string> pair in flat)
        {
            if (IsClaimed(pair.Key) || string.IsNullOrWhiteSpace(pair.Value))
            {
                continue;
            }

            extras[pair.Key] = pair.Value;
        }

        return extras;
    }

    /// <summary>
    /// Reports whether a flattened property path belongs to a named log-entry field.
    /// </summary>
    private static bool IsClaimed(string key)
    {
        int dot = key.IndexOf('.');
        string name = dot < 0 ? key : key[..dot];
        return claimedProperties.Contains(name);
    }

    /// <summary>
    /// Attempts to read timestamp and reports success without throwing for expected miss paths.
    /// </summary>
    /// <param name="root">The root supplied to the operation.</param>
    /// <param name="timestamp">The timestamp supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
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
    /// Reads string from the configured source.
    /// </summary>
    /// <param name="owner">The owner supplied to the operation.</param>
    /// <param name="name">Name of the item.</param>
    /// <returns>The value produced by the operation.</returns>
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
            _ => null,
        };

        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    /// <summary>
    /// Reads double from the configured source.
    /// </summary>
    /// <param name="owner">The owner supplied to the operation.</param>
    /// <param name="name">Name of the item.</param>
    /// <returns>The value produced by the operation.</returns>
    private static double? ReadDouble(JsonElement owner, string name)
    {
        if (!TryGetProperty(owner, name, out JsonElement value))
        {
            return null;
        }

        if ((value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out double number)) ||
            (value.ValueKind == JsonValueKind.String &&
             double.TryParse(value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out number)))
        {
            return number;
        }

        return null;
    }

    /// <summary>
    /// Reads int 32 from the configured source.
    /// </summary>
    /// <param name="owner">The owner supplied to the operation.</param>
    /// <param name="name">Name of the item.</param>
    /// <returns>The value produced by the operation.</returns>
    private static int? ReadInt32(JsonElement owner, string name)
    {
        if (!TryGetProperty(owner, name, out JsonElement value))
        {
            return null;
        }

        if ((value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number)) ||
            (value.ValueKind == JsonValueKind.String &&
             int.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out number)))
        {
            return number;
        }

        return null;
    }

    /// <summary>
    /// Attempts to get property and reports success without throwing for expected miss paths.
    /// </summary>
    /// <param name="owner">The owner supplied to the operation.</param>
    /// <param name="name">Name of the item.</param>
    /// <param name="value">Input value to evaluate or transform.</param>
    /// <returns>The value produced by the operation.</returns>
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
