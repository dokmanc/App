namespace App.Application.Logging;

/// <summary>
/// Source location captured for a log line.
/// </summary>
public sealed record CallerDetail(
    string? File,
    string? Method,
    int? Line);
