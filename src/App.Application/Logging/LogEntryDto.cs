namespace App.Application.Logging;

/// <summary>
/// One log line as the log page shows it. Named groups are the fields the page knows.
/// <see cref="Extras"/> holds every other Serilog property.
/// </summary>
/// <param name="Timestamp">Time at which the log event occurred.</param>
/// <param name="Level">Severity of the log event.</param>
/// <param name="Message">Rendered log message.</param>
/// <param name="Exception">The exception supplied to the operation.</param>
/// <param name="SourceContext">Source context recorded with the log event.</param>
/// <param name="Commit">Commit identifier recorded with the log event.</param>
/// <param name="Sql">SQL details recorded with the log event, when available.</param>
/// <param name="Caller">Caller information recorded with the log event, when available.</param>
/// <param name="Scope">Request scope recorded with the log event.</param>
/// <param name="Route">Request route recorded with the log event.</param>
/// <param name="Extras">Additional properties recorded with the log event.</param>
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
