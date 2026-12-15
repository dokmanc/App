namespace App.Application.Logging;

/// <summary>
/// Identifiers that tie a line to a browser session, connection, request, trace, and span.
/// </summary>
public sealed record RequestScope(
    string? SessionId,
    string? ConnectionId,
    string? RequestId,
    string? TraceId,
    string? SpanId);
