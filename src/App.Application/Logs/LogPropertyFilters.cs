using App.Application.Logging;

namespace App.Application.Logs;

/// <summary>
/// Defines supported log-query dimensions and curated filter groups used by the log viewer UI.
/// </summary>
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

    /// <summary>
    /// Gets the a ll produced by this logpropertyfilters used by this component.
    /// </summary>
    public static IReadOnlyList<Definition> All { get; } =
    [
        traceId,
        spanId,
        connectionId,
        actionId,
        actionName,
        requestPath
    ];

    /// <summary>
    /// Returns the value associated with a filter definition for the given log entry.
    /// </summary>
    /// <param name="entry">The entry parameter.</param>
    /// <param name="field">The field parameter.</param>
    /// <returns>The value produced by the operation.</returns>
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

    /// <summary>
    /// Evaluates whether any.
    /// </summary>
    /// <param name="entry">The entry parameter.</param>
    /// <param name="fields">The fields parameter.</param>
    /// <returns>The value produced by the operation.</returns>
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

    /// <summary>
    /// Resolves a user-facing label for a filter key.
    /// </summary>
    /// <param name="extraKey">The extra key parameter.</param>
    /// <returns>The value produced by the operation.</returns>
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
