using App.Application.Logging;

namespace App.Application.Abstractions;

public interface ILogReader
{
    IReadOnlyList<LogFileDto> ListFiles();

    Task<IReadOnlyList<LogEntryDto>> ReadAsync(string fileName, CancellationToken cancellationToken = default);
}
