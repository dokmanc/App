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
