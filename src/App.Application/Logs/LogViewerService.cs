using RazorApp.Application.Abstractions;
using RazorApp.Application.Logging;

namespace RazorApp.Application.Logs;

public sealed class LogViewerService : ILogViewerService
{
    private readonly ILogReader _logReader;

    public LogViewerService(ILogReader logReader)
    {
        _logReader = logReader;
    }

    public IReadOnlyList<LogFileDto> ListLogFiles() => _logReader.ListFiles();

    public async Task<IReadOnlyList<LogEntryDto>> GetLogsAsync(
        string fileName,
        string? level,
        CancellationToken cancellationToken = default)
    {
        var entries = await _logReader.ReadAsync(fileName, cancellationToken);

        if (TryGetMinimumRank(level, out var minimumRank))
        {
            entries = entries
                .Where(entry => GetRank(entry.Level) >= minimumRank)
                .ToList();
        }

        return entries
            .OrderByDescending(entry => entry.Timestamp)
            .ToList();
    }

    private static bool TryGetMinimumRank(string? level, out int rank)
    {
        rank = 0;
        if (string.IsNullOrWhiteSpace(level) || level.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        rank = GetRank(level);
        return true;
    }

    private static int GetRank(string? level) => level?.ToUpperInvariant() switch
    {
        "VERBOSE" => 0,
        "DEBUG" => 1,
        "INFORMATION" => 2,
        "WARNING" => 3,
        "ERROR" => 4,
        "FATAL" => 5,
        _ => -1
    };
}
