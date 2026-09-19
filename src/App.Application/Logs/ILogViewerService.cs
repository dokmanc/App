using RazorApp.Application.Logging;

namespace RazorApp.Application.Logs;

public interface ILogViewerService
{
    IReadOnlyList<LogFileDto> ListLogFiles();

    Task<IReadOnlyList<LogEntryDto>> GetLogsAsync(
        string fileName,
        string? level,
        CancellationToken cancellationToken = default);
}
