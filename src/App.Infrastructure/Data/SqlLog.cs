namespace App.Infrastructure.Data;

/// <summary>
/// Holds the description and call site for the SQL command executing on this async flow.
/// <see cref="SqlCommands"/> sets them for one call. <see cref="LoggingDbCommand"/> reads them.
/// </summary>
internal static class SqlLog
{
    private static readonly AsyncLocal<State?> current = new();

    /// <summary>
    /// Gets the description for the command executing on this async flow.
    /// </summary>
    public static string? Description =>
        string.IsNullOrWhiteSpace(current.Value?.Message) ? null : current.Value.Message;

    /// <summary>
    /// Gets the repository call that named this command, when one was supplied.
    /// </summary>
    public static CallSite? Site => current.Value is { File: { Length: > 0 } file } state
        ? new CallSite(state.Method, file, state.Line)
        : null;

    /// <summary>
    /// Sets the description and call site until the returned scope is disposed.
    /// </summary>
    public static IDisposable Describe(string? message, string method, string file, int line)
    {
        State? previous = current.Value;
        current.Value = new State(message, method, file, line);
        return new Scope(previous);
    }

    internal readonly record struct CallSite(string Method, string File, int Line);

    private sealed record State(string? Message, string Method, string File, int Line);

    private sealed class Scope(State? previous) : IDisposable
    {
        public void Dispose() => current.Value = previous;
    }
}
