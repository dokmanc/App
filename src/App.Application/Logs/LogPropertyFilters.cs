using App.Application.Logging;

namespace App.Application.Logs;

/// <summary>
/// Defines supported log-query dimensions and curated filter groups used by the log viewer UI.
/// </summary>
public static class LogPropertyFilters
{
    private static readonly Definition connectionId = new("connectionId", "ConnectionId");
    private static readonly Definition requestId = new("requestId", "RequestId");
    private static readonly Definition traceId = new("traceId", "TraceId");
    private static readonly Definition spanId = new("spanId", "SpanId");
    private static readonly Definition sessionId = new("sessionId", "SessionId");
    private static readonly Definition actionId = new("actionId", "ActionId");
    private static readonly Definition actionName = new("actionName", "ActionName");
    private static readonly Definition requestPath = new("requestPath", "RequestPath");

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
    public static string? Value(LogEntryDto entry, Definition field) => field.QueryName switch
    {
        "sessionId" => entry.Scope.SessionId,
        "connectionId" => entry.Scope.ConnectionId,
        "requestId" => entry.Scope.RequestId,
        "traceId" => entry.Scope.TraceId,
        "spanId" => entry.Scope.SpanId,
        "actionId" => entry.Route.ActionId,
        "actionName" => entry.Route.ActionName,
        "requestPath" => entry.Route.RequestPath,
        _ => null
    };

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

        return extraKey.StartsWith(prefix, StringComparison.Ordinal)
            ? extraKey[prefix.Length..]
            : extraKey;
    }

    /// <summary>
    /// Reports whether <paramref name="key"/> names an identity that can be an exact filter.
    /// Durations and counts stay as text.
    /// </summary>
    /// <param name="key">
    /// The extra property key, with or without a <c>Properties.</c> prefix.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when a click on the value should filter the log.
    /// </returns>
    public static bool IsFilterableExtra(string key)
    {
        string name = DisplayName(key);

        return !name.EndsWith("Ms", StringComparison.Ordinal)
            && !name.EndsWith("Seconds", StringComparison.Ordinal)
            && !name.EndsWith("Count", StringComparison.Ordinal);
    }
}
