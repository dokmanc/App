namespace App.Application.Logging;

/// <summary>
/// Identifiers that tie a line to a browser session, connection, request, trace, and span.
/// </summary>
/// <param name="SessionId">The session id supplied to the operation.</param>
/// <param name="ConnectionId">The connection id supplied to the operation.</param>
/// <param name="RequestId">The request id supplied to the operation.</param>
/// <param name="TraceId">The trace id supplied to the operation.</param>
/// <param name="SpanId">The span id supplied to the operation.</param>
public sealed record RequestScope(
    string? SessionId,
    string? ConnectionId,
    string? RequestId,
    string? TraceId,
    string? SpanId);
