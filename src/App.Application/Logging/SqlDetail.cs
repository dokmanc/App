namespace App.Application.Logging;

/// <summary>
/// SQL text, the database key, bound parameters, and duration for a database trace line.
/// </summary>
public sealed record SqlDetail(string? Text, double? ElapsedSeconds, string? Parameters, string? Database = null);
