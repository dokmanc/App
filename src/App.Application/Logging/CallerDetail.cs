namespace App.Application.Logging;

/// <summary>
/// Source location captured for a log line.
/// </summary>
/// <param name="File">The file supplied to the operation.</param>
/// <param name="Method">The method supplied to the operation.</param>
/// <param name="Line">The line supplied to the operation.</param>
public sealed record CallerDetail(
    string? File,
    string? Method,
    int? Line);
