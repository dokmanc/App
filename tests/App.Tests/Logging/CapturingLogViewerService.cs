using App.Application.Logging;
using App.Application.Logs;

namespace App.Tests.Logging;

internal sealed class CapturingLogViewerService : ILogViewerService
{
    public IReadOnlyDictionary<string, string>? LastExtraFilters { get; private set; }

    public string? LastFileName { get; private set; }

    public IReadOnlyList<LogFileDto> ListLogFiles() =>
        // ReSharper disable once ArrangeObjectCreationWhenTypeEvident
        [new LogFileDto(DateTime.Now, Sequence: 1, FileName: "test.log.json")]; 

    public Task<IReadOnlyList<LogEntryDto>> GetLogsAsync(
        string fileName,
        string? level,
        string? requestId = null,
        string? sessionId = null,
        string? q = null,
        IReadOnlyDictionary<string, string>? extraFilters = null,
        CancellationToken cancellationToken = default)
    {
        this.LastFileName = fileName;
        this.LastExtraFilters = extraFilters is null
            ? null
            : new Dictionary<string, string>(extraFilters, StringComparer.Ordinal);

        return Task.FromResult<IReadOnlyList<LogEntryDto>>([]);
    }
}