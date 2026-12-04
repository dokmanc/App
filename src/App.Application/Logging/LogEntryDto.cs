namespace App.Application.Logging;

/// <summary>
/// One log line as the log page shows it. Named groups are the fields the page knows.
/// <see cref="Extras"/> holds every other Serilog property.
/// </summary>
public sealed record LogEntryDto(
    DateTimeOffset Timestamp,
    LogSeverity Level,
    string Message,
    string? Exception,
    string? SourceContext,
    string? Commit,
    SqlDetail? Sql,
    CallerDetail? Caller,
    RequestScope Scope,
    RequestRoute Route,
    IReadOnlyDictionary<string, string> Extras);

/// <summary>
/// SQL text, the database key, bound parameters, and duration for a database trace line.
/// </summary>
public sealed record SqlDetail(string? Text, double? ElapsedSeconds, string? Parameters, string? Database = null);

/// <summary>
/// Source location captured for a log line.
/// </summary>
public sealed record CallerDetail(
       string? File, 
       string? Method, 
       int? Line);

/// <summary>
/// Identifiers that tie a line to a browser session, connection, request, trace, and span.
/// </summary>
public sealed record RequestScope(
    string? SessionId,
    string? ConnectionId,
    string? RequestId,
    string? TraceId,
    string? SpanId);

/// <summary>
/// The page that handled the request.
/// </summary>
public sealed record RequestRoute(
    string? ActionId,
    string? ActionName,
    string? RequestPath);
