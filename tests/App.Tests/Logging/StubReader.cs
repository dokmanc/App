using App.Application.Abstractions;
using App.Application.Logging;

namespace App.Tests.Logging;

internal sealed class StubReader(IReadOnlyList<LogEntryDto> entries) : ILogReader
{
    public IReadOnlyList<LogFileDto> ListFiles() => [];

    public Task<IReadOnlyList<LogEntryDto>> ReadAsync(string fileName, CancellationToken cancellationToken = default) =>
        Task.FromResult(entries);
}
