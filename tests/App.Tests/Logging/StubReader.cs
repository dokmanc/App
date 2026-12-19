using App.Application.Abstractions;
using App.Application.Logging;

namespace App.Tests.Logging;

/// <summary>
/// Represents a stub reader.
/// </summary>
/// <param name="entries">The entries supplied to the operation.</param>
internal sealed class StubReader(IReadOnlyList<LogEntryDto> entries) : ILogReader
{
    /// <summary>
    /// Lists available log files.
    /// </summary>
    /// <returns>The files result.</returns>
    public IReadOnlyList<LogFileDto> ListFiles() => [];

    /// <summary>
    /// Reads the requested data.
    /// </summary>
    /// <param name="fileName">Name of the file to read or process.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    public Task<IReadOnlyList<LogEntryDto>> ReadAsync(string fileName, CancellationToken cancellationToken = default) =>
        Task.FromResult(entries);
}
