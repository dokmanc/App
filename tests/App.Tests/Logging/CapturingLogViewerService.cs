using App.Application.Logging;
using App.Application.Logs;

namespace App.Tests.Logging;

/// <summary>
/// Represents a capturing log viewer service.
/// </summary>
internal sealed class CapturingLogViewerService : ILogViewerService
{
    /// <summary>
    /// Gets the last extra filters.
    /// </summary>
    public IReadOnlyDictionary<string, string>? LastExtraFilters { get; private set; }

    /// <summary>
    /// Gets the last file name.
    /// </summary>
    public string? LastFileName { get; private set; }

    /// <summary>
    /// Lists log files.
    /// </summary>
    /// <returns>The log files result.</returns>
    public IReadOnlyList<LogFileDto> ListLogFiles() =>
        // ReSharper disable once ArrangeObjectCreationWhenTypeEvident
        [new LogFileDto(DateTime.Now, Sequence: 1, FileName: "test.log.json")];

    /// <summary>
    /// Gets logs.
    /// </summary>
    /// <param name="fileName">Name of the file to read or process.</param>
    /// <param name="level">The level supplied to the operation.</param>
    /// <param name="requestId">The request id supplied to the operation.</param>
    /// <param name="sessionId">The session id supplied to the operation.</param>
    /// <param name="q">The q supplied to the operation.</param>
    /// <param name="extraFilters">The extra filters supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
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