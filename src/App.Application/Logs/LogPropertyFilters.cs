using App.Application.Logging;

namespace App.Application.Logs;

public static class LogPropertyFilters
{
    private static readonly Definition connectionId = new("connectionId", "Properties.ConnectionId", "ConnectionId");
    private static readonly Definition requestId = new("requestId", "RequestId", "RequestId");
    private static readonly Definition traceId = new("traceId", "TraceId", "TraceId");
    private static readonly Definition spanId = new("spanId", "SpanId", "SpanId");
    private static readonly Definition sessionId = new("sessionId", "SessionId", "SessionId");
    private static readonly Definition actionId = new("actionId", "Properties.ActionId", "ActionId");
    private static readonly Definition actionName = new("actionName", "Properties.ActionName", "ActionName");
    private static readonly Definition requestPath = new("requestPath", "Properties.RequestPath", "RequestPath");

    public sealed record Definition(string QueryName, string ExtraKey, string Label);

    /// <summary>The browser session, then one connection, then the request, its trace, and its span.</summary>
    public static IReadOnlyList<Definition> Scope { get; } = [sessionId, connectionId, requestId, traceId, spanId];

    /// <summary>The page that handled the request.</summary>
    public static IReadOnlyList<Definition> Route { get; } = [actionId, actionName, requestPath];

    public static IReadOnlyList<Definition> All { get; } =
    [
        traceId,
        spanId,
        connectionId,
        actionId,
        actionName,
        requestPath
    ];

    public static string? Value(LogEntryDto entry, Definition field)
    {
        if (field.QueryName == "requestId")
        {
            return entry.RequestId;
        }

        if (field.QueryName == "sessionId")
        {
            return entry.SessionId;
        }

        if (entry.Extras.TryGetValue(field.ExtraKey, out string? value))
        {
            return value;
        }

        return null;
    }

    public static bool HasAny(LogEntryDto entry, IReadOnlyList<Definition> fields)
    {
        foreach (Definition field in fields)
        {
            if (!string.IsNullOrWhiteSpace(Value(entry, field)))
            {
                return true;
            }
        }

        return false;
    }

    public static string DisplayName(string extraKey)
    {
        const string prefix = "Properties.";

        if (extraKey.StartsWith(prefix, StringComparison.Ordinal))
        {
            return extraKey[prefix.Length..];
        }

        return extraKey;
    }
}
