namespace App.Infrastructure.Data;

/// <summary>
/// Holds the description and call site for the SQL command executing on this async flow.
/// <see cref="SqlCommands"/> and <see cref="AdoCommands"/> set them for one call. <see cref="LoggingDbCommand"/> reads them.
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
    public static CallSite? Site
    {
        get
        {
            State? state = current.Value;

            if (state != null && !string.IsNullOrEmpty(state.File))
            {
                return new CallSite(state.Method, state.File, state.Line);
            }

            return null;
        }
    }

    /// <summary>
    /// Reports whether the current command asked to omit this parameter value from the log.
    /// </summary>
    public static bool IsRedacted(string? parameterName)
    {
        HashSet<string>? names = current.Value?.Redacted;
        return names is not null && names.Contains(ParameterName(parameterName));
    }

    /// <summary>
    /// Sets the description, call site, and omitted parameter names until the returned scope is disposed.
    /// </summary>
    public static IDisposable Describe(
        string? message,
        string method,
        string file,
        int line,
        IEnumerable<string>? redact = null)
    {
        State? previous = current.Value;
        current.Value = new State(message, method, file, line, RedactedNames(redact));
        return new Scope(previous);
    }

    private static HashSet<string> RedactedNames(IEnumerable<string>? redact)
    {
        HashSet<string> names = new(StringComparer.OrdinalIgnoreCase);
        if (redact is null)
        {
            return names;
        }

        foreach (string name in redact)
        {
            if (!string.IsNullOrWhiteSpace(name))
            {
                names.Add(ParameterName(name));
            }
        }

        return names;
    }

    private static string ParameterName(string? parameterName)
    {
        if (string.IsNullOrWhiteSpace(parameterName))
        {
            return string.Empty;
        }

        return parameterName[0] is ':' or '@'
            ? parameterName[1..]
            : parameterName;
    }

    internal readonly record struct CallSite(string Method, string File, int Line);

    private sealed record State(string? Message, string Method, string File, int Line, HashSet<string> Redacted);

    private sealed class Scope(State? previous) : IDisposable
    {
        public void Dispose() => current.Value = previous;
    }
}
