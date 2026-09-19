using RazorApp.Application.Logging;

namespace RazorApp.Application.Abstractions;

public interface ILogReader
{
    IReadOnlyList<LogFileDto> ListFiles();

    Task<IReadOnlyList<LogEntryDto>> ReadAsync(string fileName, CancellationToken cancellationToken = default);
}
