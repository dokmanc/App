namespace App.Application.Logging;

/// <summary>
/// SQL text, the database key, bound parameters, and duration for a database trace line.
/// </summary>
/// <param name="Text">The text supplied to the operation.</param>
/// <param name="ElapsedSeconds">The elapsed seconds supplied to the operation.</param>
/// <param name="Parameters">The parameters supplied to the operation.</param>
/// <param name="Database">The database supplied to the operation.</param>
public sealed record SqlDetail(string? Text, double? ElapsedSeconds, string? Parameters, string? Database = null);
