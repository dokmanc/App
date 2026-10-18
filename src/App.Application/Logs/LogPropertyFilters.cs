namespace App.Application.Logs;

public static class LogPropertyFilters
{
    public sealed record Definition(string QueryName, string ExtraKey, string Label);

    public static IReadOnlyList<Definition> All { get; } =
    [
        new("traceId", "TraceId", "TraceId"),
        new("spanId", "SpanId", "SpanId"),
        new("connectionId", "Properties.ConnectionId", "ConnectionId"),
        new("actionId", "Properties.ActionId", "ActionId"),
        new("actionName", "Properties.ActionName", "ActionName"),
        new("requestPath", "Properties.RequestPath", "RequestPath")
    ];
}
