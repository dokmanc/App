using App.Application.Logging;

namespace App.Application.Logs;

public interface ILogViewerService
{
    IReadOnlyList<LogFileDto> ListLogFiles();

    Task<IReadOnlyList<LogEntryDto>> GetLogsAsync(
        string fileName,
        string? level,
        string? requestId = null,
        string? sessionId = null,
        string? q = null,
        IReadOnlyDictionary<string, string>? extraFilters = null,
        CancellationToken cancellationToken = default);
}
