using System.Globalization;
using Microsoft.Extensions.Options;
using Microsoft.VisualBasic.FileIO;
using App.Application.Abstractions;
using App.Application.Logging;

namespace App.Infrastructure.Logging;

public sealed class CsvLogReader : ILogReader
{
    private readonly LogFileOptions options;

    public CsvLogReader(IOptions<LogFileOptions> options)
    {
        this.options = options.Value;
    }

    public IReadOnlyList<LogFileDto> ListFiles()
    {
        if (!Directory.Exists(this.options.Directory))
        {
            return [];
        }

        var files = new List<LogFileDto>();

        foreach (var path in Directory.EnumerateFiles(this.options.Directory, "*.csv"))
        {
            var fileName = Path.GetFileName(path);

            if (!LogFileNames.TryParse(fileName, out LogFileStamp stamp))
            {
                continue;
            }

            files.Add(new LogFileDto(
                stamp.Date,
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

    public Task<IReadOnlyList<LogEntryDto>> ReadAsync(string fileName, CancellationToken cancellationToken = default)
    {
        fileName = Path.GetFileName(fileName);

        if (!LogFileNames.TryParse(fileName, out DateOnly _))
        {
            return Task.FromResult<IReadOnlyList<LogEntryDto>>([]);
        }

        var path = Path.Combine(this.options.Directory, fileName);

        if (!File.Exists(path))
        {
            return Task.FromResult<IReadOnlyList<LogEntryDto>>([]);
        }

        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite);
        using var parser = new TextFieldParser(stream);
        parser.TextFieldType = FieldType.Delimited;
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;
        parser.TrimWhiteSpace = false;

        var entries = new List<LogEntryDto>();
        var isHeader = true;

        while (!parser.EndOfData)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string[]? record;
            try
            {
                record = parser.ReadFields();
            }
            catch (MalformedLineException)
            {
                continue;
            }

            if (record is null)
            {
                continue;
            }

            if (isHeader)
            {
                isHeader = false;

                if (record.Length > 0 &&
                    record[0].Equals("Timestamp", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
            }

            if (record.Length == 0 || record.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            if (!DateTimeOffset.TryParse(
                    Get(record, 0),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out var timestamp))
            {
                continue;
            }

            entries.Add(new LogEntryDto(
                timestamp,
                Get(record, 1) ?? string.Empty,
                Get(record, 2) ?? string.Empty,
                EmptyToNull(Get(record, 3)),
                EmptyToNull(Get(record, 4)),
                EmptyToNull(Get(record, 5)),
                double.TryParse(
                    Get(record, 6),
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out var elapsedSeconds)
                    ? elapsedSeconds
                    : null,
                EmptyToNull(Get(record, 7)),
                EmptyToNull(Get(record, 8)),
                EmptyToNull(Get(record, 9)),
                int.TryParse(Get(record, 10), out var callerLine) ? callerLine : null,
                EmptyToNull(Get(record, 11)),
                EmptyToNull(Get(record, 12)),
                EmptyToNull(Get(record, 13))));
        }

        

        return Task.FromResult<IReadOnlyList<LogEntryDto>>(entries);
    }

    private static string? Get(IReadOnlyList<string> record, int index) =>
        index < record.Count ? record[index] : null;

    private static string? EmptyToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;
}
