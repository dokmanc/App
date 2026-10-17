using System.Text;
using System.Text.Json;

namespace App.Application.Logging.Flatten;

public static class NdjsonCsvExporter
{
    public static async Task ExportAsync(
        Stream source,
        Stream destination,
        JsonFlattenOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(destination);

        if (!source.CanSeek)
        {
            throw new ArgumentException("The JSON stream must be seekable so the header can be collected before rows are written.", nameof(source));
        }

        options ??= new JsonFlattenOptions();

        HashSet<string> names = await CollectColumnsAsync(source, options, cancellationToken);
        List<string> columns = OrderColumns(names, options.PreferredColumnOrder);

        source.Position = 0;

        await using StreamWriter writer = new(
            destination,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: true),
            bufferSize: 1024,
            leaveOpen: true);

        await WriteRowAsync(writer, columns, cancellationToken);

        await foreach (Dictionary<string, string> leaves in ReadLeavesAsync(source, options, cancellationToken))
        {
            string[] cells = new string[columns.Count];

            for (int i = 0; i < columns.Count; i++)
            {
                cells[i] = leaves.TryGetValue(columns[i], out string? value) ? value : string.Empty;
            }

            await WriteRowAsync(writer, cells, cancellationToken);
        }

        await writer.FlushAsync(cancellationToken);
    }

    public static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        if (value[0] is '=' or '+' or '-' or '@')
        {
            value = "\t" + value;
        }

        bool mustQuote = false;

        foreach (char ch in value)
        {
            if (ch is ',' or '"' or '\r' or '\n')
            {
                mustQuote = true;
                break;
            }
        }

        if (!mustQuote)
        {
            return value;
        }

        StringBuilder builder = new(value.Length + 2);
        builder.Append('"');

        foreach (char ch in value)
        {
            if (ch == '"')
            {
                builder.Append('"');
            }

            builder.Append(ch);
        }

        builder.Append('"');
        return builder.ToString();
    }

    private static async Task<HashSet<string>> CollectColumnsAsync(
        Stream source,
        JsonFlattenOptions options,
        CancellationToken cancellationToken)
    {
        HashSet<string> names = new(StringComparer.Ordinal);

        await foreach (Dictionary<string, string> leaves in ReadLeavesAsync(source, options, cancellationToken))
        {
            foreach (string name in leaves.Keys)
            {
                names.Add(name);
            }
        }

        return names;
    }

    private static List<string> OrderColumns(HashSet<string> names, IReadOnlyList<string> preferredOrder)
    {
        List<string> columns = new(names.Count);

        foreach (string name in preferredOrder)
        {
            if (names.Remove(name))
            {
                columns.Add(name);
            }
        }

        List<string> rest = new(names);
        rest.Sort(StringComparer.Ordinal);
        columns.AddRange(rest);
        return columns;
    }

    private static async IAsyncEnumerable<Dictionary<string, string>> ReadLeavesAsync(
        Stream source,
        JsonFlattenOptions options,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using StreamReader reader = new(
            source,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: true,
            bufferSize: 1024,
            leaveOpen: true);

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string? line = await reader.ReadLineAsync(cancellationToken);

            if (line is null)
            {
                yield break;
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
                yield return JsonFlattener.Flatten(document.RootElement, options);
            }
        }
    }

    private static async Task WriteRowAsync(StreamWriter writer, IReadOnlyList<string> cells, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        for (int i = 0; i < cells.Count; i++)
        {
            if (i > 0)
            {
                await writer.WriteAsync(",".AsMemory(), cancellationToken);
            }

            await writer.WriteAsync(Escape(cells[i]).AsMemory(), cancellationToken);
        }

        await writer.WriteLineAsync();
    }
}
