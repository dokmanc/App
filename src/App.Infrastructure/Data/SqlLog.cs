namespace App.Infrastructure.Data;

/// <summary>
/// Holds the description for the SQL command executing on this async flow.
/// <see cref="SqlCommands"/> sets it for one call. <see cref="LoggingDbCommand"/> reads it.
/// </summary>
internal static class SqlLog
{
    private static readonly AsyncLocal<string?> description = new();

    /// <summary>
    /// Gets the description for the command executing on this async flow.
    /// </summary>
    public static string? Description =>
        string.IsNullOrWhiteSpace(description.Value) ? null : description.Value;

    /// <summary>
    /// Sets the description until the returned scope is disposed.
    /// </summary>
    public static IDisposable Describe(string? message)
    {
        string? previous = description.Value;
        description.Value = message;
        return new Scope(previous);
    }

    private sealed class Scope(string? previous) : IDisposable
    {
        public void Dispose() => description.Value = previous;
    }
}
