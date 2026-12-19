using App.Application.Logging;

namespace App.Application.Logs;

/// <summary>
/// Defines supported log-query dimensions and curated filter groups used by the log viewer UI.
/// </summary>
public static class LogPropertyFilters
{
    /// <summary>
    /// Initializes static members of the <see cref="LogPropertyFilters"/> class.
    /// </summary>
    static LogPropertyFilters()
    {
        Scope = [sessionId, connectionId, requestId, traceId, spanId];
        Route = [actionId, actionName, requestPath];
        All = [traceId, spanId, connectionId, actionId, actionName, requestPath];
    }

    /// <summary>Gets the browser session, then one connection, then the request, its trace, and its span.</summary>
    public static IReadOnlyList<Definition> Scope { get; }

    /// <summary>Gets the page that handled the request.</summary>
    public static IReadOnlyList<Definition> Route { get; }

    /// <summary>
    /// Gets named query dimensions the log viewer applies beyond session and request id.
    /// </summary>
    public static IReadOnlyList<Definition> All { get; }

    /// <summary>
    /// Returns the value associated with a filter definition for the given log entry.
    /// </summary>
    /// <param name="entry">The entry supplied to the operation.</param>
    /// <param name="field">The field supplied to the operation.</param>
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
        _ => null,
    };

    /// <summary>
    /// Evaluates whether any.
    /// </summary>
    /// <param name="entry">The entry supplied to the operation.</param>
    /// <param name="fields">The fields supplied to the operation.</param>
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
    /// <param name="extraKey">The extra key supplied to the operation.</param>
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
    /// Known measurements stay as text.
    /// </summary>
    /// <param name="key">
    /// The extra property key, with or without a <c>Properties.</c> prefix.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when a click on the value should filter the log.
    /// </returns>
    public static bool IsFilterableExtra(string key) =>
        !nonFilterableExtras.Contains(DisplayName(key));

    private static readonly Definition connectionId = new("connectionId", "ConnectionId");

    private static readonly Definition requestId = new("requestId", "RequestId");

    private static readonly Definition traceId = new("traceId", "TraceId");

    private static readonly Definition spanId = new("spanId", "SpanId");

    private static readonly Definition sessionId = new("sessionId", "SessionId");

    private static readonly Definition actionId = new("actionId", "ActionId");

    private static readonly Definition actionName = new("actionName", "ActionName");

    private static readonly Definition requestPath = new("requestPath", "RequestPath");

    private static readonly HashSet<string> nonFilterableExtras = new(StringComparer.OrdinalIgnoreCase)
    {
        "elapsedMs",
    };
}
