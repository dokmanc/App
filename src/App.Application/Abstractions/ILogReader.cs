using App.Application.Logging;

namespace App.Application.Abstractions;

/// <summary>
/// Defines the contract for log reader.
/// </summary>
public interface ILogReader
{
    /// <summary>
    /// Lists available log files.
    /// </summary>
    /// <returns>The files result.</returns>
    IReadOnlyList<LogFileDto> ListFiles();

    /// <summary>
    /// Reads the requested data.
    /// </summary>
    /// <param name="fileName">Name of the file to read or process.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    Task<IReadOnlyList<LogEntryDto>> ReadAsync(string fileName, CancellationToken cancellationToken = default);
}
