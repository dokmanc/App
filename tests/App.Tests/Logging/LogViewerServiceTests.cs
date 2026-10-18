using App.Application.Abstractions;
using App.Application.Logging;
using App.Application.Logs;

namespace App.Tests.Logging;

public class LogViewerServiceTests
{
    [Fact]
    public async Task GetLogsAsyncKeepsRequestAndExtraFiltersTogether()
    {
        LogEntryDto match = Entry("req-1", "trace-1", "action-1", DateTimeOffset.Parse("2026-10-17T12:00:00Z"));
        LogEntryDto otherTrace = Entry("req-1", "trace-2", "action-1", DateTimeOffset.Parse("2026-10-17T12:01:00Z"));
        LogEntryDto otherRequest = Entry("req-2", "trace-1", "action-1", DateTimeOffset.Parse("2026-10-17T12:02:00Z"));
        LogViewerService service = new(new StubReader([match, otherTrace, otherRequest]));
        Dictionary<string, string> extraFilters = new()
        {
            ["traceId"] = "trace-1",
            ["actionId"] = "action-1"
        };

        IReadOnlyList<LogEntryDto> entries = await service.GetLogsAsync(
            "log.json",
            level: null,
            requestId: "req-1",
            extraFilters: extraFilters);

        LogEntryDto entry = Assert.Single(entries);
        Assert.Equal("trace-1", entry.Extras["TraceId"]);
        Assert.Equal("req-1", entry.RequestId);
    }

    private static LogEntryDto Entry(string requestId, string traceId, string actionId, DateTimeOffset timestamp) =>
        new(
            timestamp,
            "Information",
            "hello",
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            requestId,
            null,
            null,
            new Dictionary<string, string>
            {
                ["TraceId"] = traceId,
                ["Properties.ActionId"] = actionId
            });

    private sealed class StubReader(IReadOnlyList<LogEntryDto> entries) : ILogReader
    {
        public IReadOnlyList<LogFileDto> ListFiles() => [];

        public Task<IReadOnlyList<LogEntryDto>> ReadAsync(string fileName, CancellationToken cancellationToken = default) =>
            Task.FromResult(entries);
    }
}
