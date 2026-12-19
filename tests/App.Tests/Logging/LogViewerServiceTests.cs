using System.Globalization;
using App.Application.Logging;
using App.Application.Logs;

namespace App.Tests.Logging;

/// <summary>
/// Tests log viewer service behavior.
/// </summary>
public class LogViewerServiceTests
{
    /// <summary>
    /// Verifies <c>GetLogsAsyncKeepsRequestAndExtraFiltersTogether</c> behavior.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task GetLogsAsyncKeepsRequestAndExtraFiltersTogether()
    {
        LogEntryDto match = Entry("req-1", "trace-1", "action-1", Timestamp("2026-10-17T12:00:00Z"));
        LogEntryDto otherTrace = Entry("req-1", "trace-2", "action-1", Timestamp("2026-10-17T12:01:00Z"));
        LogEntryDto otherRequest = Entry("req-2", "trace-1", "action-1", Timestamp("2026-10-17T12:02:00Z"));
        LogViewerService service = new(new StubReader([match, otherTrace, otherRequest]));
        Dictionary<string, string> extraFilters = new()
        {
            ["traceId"] = "trace-1",
            ["actionId"] = "action-1",
        };

        IReadOnlyList<LogEntryDto> entries = await service.GetLogsAsync(
            "log.json",
            level: null,
            requestId: "req-1",
            extraFilters: extraFilters);

        LogEntryDto entry = Assert.Single(entries);
        Assert.Equal("trace-1", entry.Scope.TraceId);
        Assert.Equal("req-1", entry.Scope.RequestId);
    }

    /// <summary>
    /// Verifies that <c>GetLogsAsync</c> keeps entries whose extra property matches.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task GetLogsAsync_KeepsEntriesWhoseExtraPropertyMatches()
    {
        LogEntryDto match = Entry("req-1", "trace-1", "action-1", Timestamp("2026-10-17T12:00:00Z")) with
        {
            Extras = new Dictionary<string, string> { ["message"] = "Updating the rate" },
        };
        LogEntryDto other = Entry("req-1", "trace-1", "action-1", Timestamp("2026-10-17T12:01:00Z")) with
        {
            Extras = new Dictionary<string, string> { ["message"] = "Re-displaying the rate screen" },
        };
        LogViewerService service = new(new StubReader([match, other]));
        Dictionary<string, string> extraFilters = new()
        {
            ["message"] = "Updating the rate",
        };

        IReadOnlyList<LogEntryDto> entries = await service.GetLogsAsync(
            "log.json",
            level: null,
            extraFilters: extraFilters);

        LogEntryDto entry = Assert.Single(entries);
        Assert.Equal("Updating the rate", entry.Extras["message"]);
    }

    /// <summary>
    /// Verifies that <c>GetLogsAsync</c> requires every extra property.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task GetLogsAsync_RequiresEveryExtraProperty()
    {
        LogEntryDto match = Entry("req-1", "trace-1", "action-1", Timestamp("2026-10-17T12:00:00Z")) with
        {
            Extras = new Dictionary<string, string>
            {
                ["message"] = "Updating the rate",
                ["timerId"] = "abc12345",
            },
        };
        LogEntryDto otherMessage = Entry("req-1", "trace-1", "action-1", Timestamp("2026-10-17T12:01:00Z")) with
        {
            Extras = new Dictionary<string, string>
            {
                ["message"] = "Re-displaying the rate screen",
                ["timerId"] = "abc12345",
            },
        };
        LogEntryDto otherTimer = Entry("req-1", "trace-1", "action-1", Timestamp("2026-10-17T12:02:00Z")) with
        {
            Extras = new Dictionary<string, string>
            {
                ["message"] = "Updating the rate",
                ["timerId"] = "ffffffff",
            },
        };
        LogViewerService service = new(new StubReader([match, otherMessage, otherTimer]));
        Dictionary<string, string> extraFilters = new()
        {
            ["message"] = "Updating the rate",
            ["timerId"] = "abc12345",
        };

        IReadOnlyList<LogEntryDto> entries = await service.GetLogsAsync(
            "log.json",
            level: null,
            extraFilters: extraFilters);

        LogEntryDto entry = Assert.Single(entries);
        Assert.Equal("abc12345", entry.Extras["timerId"]);
    }

    /// <summary>
    /// Verifies <c>MessageAndTimerIdAreFilterableMeasurementsAreNot</c> behavior.
    /// </summary>
    [Fact]
    public void MessageAndTimerIdAreFilterableMeasurementsAreNot()
    {
        Assert.True(LogPropertyFilters.IsFilterableExtra("message"));
        Assert.True(LogPropertyFilters.IsFilterableExtra("timerId"));
        Assert.True(LogPropertyFilters.IsFilterableExtra("ItemCount"));
        Assert.False(LogPropertyFilters.IsFilterableExtra("elapsedMs"));
        Assert.False(LogPropertyFilters.IsFilterableExtra("ElapsedMs"));
        Assert.False(LogPropertyFilters.IsFilterableExtra("Properties.elapsedMs"));
        Assert.False(LogPropertyFilters.IsFilterableExtra("Properties.ELAPSEDMS"));
    }

    /// <summary>
    /// Verifies <c>IdentifierGroupsRunBroadToNarrowThenRoute</c> behavior.
    /// </summary>
    [Fact]
    public void IdentifierGroupsRunBroadToNarrowThenRoute()
    {
        Assert.Equal(
            ["sessionId", "connectionId", "requestId", "traceId", "spanId"],
            LogPropertyFilters.Scope.Select(field => field.QueryName));

        Assert.Equal(
            ["actionId", "actionName", "requestPath"],
            LogPropertyFilters.Route.Select(field => field.QueryName));

        LogEntryDto entry = Entry("req-1", "trace-1", "action-1", Timestamp("2026-10-17T12:00:00Z"));
        Assert.Equal("req-1", LogPropertyFilters.Value(entry, LogPropertyFilters.Scope[2]));
        Assert.Equal("trace-1", LogPropertyFilters.Value(entry, LogPropertyFilters.Scope[3]));
    }

    /// <summary>
    /// Verifies <c>DisplayNameDropsOnlyALeadingPropertiesPrefix</c> behavior.
    /// </summary>
    [Fact]
    public void DisplayNameDropsOnlyALeadingPropertiesPrefix()
    {
        Assert.Equal("ActionId", LogPropertyFilters.DisplayName("Properties.ActionId"));
        Assert.Equal("RequestPath", LogPropertyFilters.DisplayName("Properties.RequestPath"));
        Assert.Equal("TraceId", LogPropertyFilters.DisplayName("TraceId"));
        Assert.Equal("EventId.Id", LogPropertyFilters.DisplayName("EventId.Id"));
        Assert.Equal("Renderings.Elapsed.0.Format", LogPropertyFilters.DisplayName("Renderings.Elapsed.0.Format"));
    }

    private static DateTimeOffset Timestamp(string value) =>
        DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

    private static LogEntryDto Entry(string requestId, string traceId, string actionId, DateTimeOffset timestamp) =>
        new(
            timestamp,
            LogSeverity.Information,
            "hello",
            Exception: null,
            SourceContext: null,
            Commit: null,
            Sql: null,
            Caller: null,
            new RequestScope(SessionId: null, ConnectionId: null, requestId, traceId, SpanId: null),
            new RequestRoute(actionId, ActionName: null, RequestPath: null),
            Extras: new Dictionary<string, string>());
}
