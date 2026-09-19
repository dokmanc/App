using App.Application.Logging;

namespace App.Application.Logs;

public interface ILogViewerService
{
    IReadOnlyList<LogFileDto> ListLogFiles();

    Task<IReadOnlyList<LogEntryDto>> GetLogsAsync(
        string fileName,
        string? level,
        CancellationToken cancellationToken = default);
}
