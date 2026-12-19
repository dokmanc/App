using App.Application.Logging;

namespace App.Application.Logs;

/// <summary>
/// Defines the contract for log viewer service.
/// </summary>
public interface ILogViewerService
{
    /// <summary>
    /// Lists log files.
    /// </summary>
    /// <returns>The log files result.</returns>
    IReadOnlyList<LogFileDto> ListLogFiles();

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
    Task<IReadOnlyList<LogEntryDto>> GetLogsAsync(
        string fileName,
        string? level,
        string? requestId = null,
        string? sessionId = null,
        string? q = null,
        IReadOnlyDictionary<string, string>? extraFilters = null,
        CancellationToken cancellationToken = default);
}
