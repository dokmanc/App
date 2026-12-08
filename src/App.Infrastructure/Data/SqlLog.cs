namespace App.Infrastructure.Data;

/// <summary>
/// Holds the description for the SQL command executing on this async flow.
/// The repository sets it for one call. <see cref="LoggingDbCommand"/> reads it.
/// The execute call supplies the caller line.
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
    /// Reports whether the current command asked to omit this parameter value from the log.
    /// </summary>
    public static bool IsRedacted(string? parameterName)
    {
        HashSet<string>? names = current.Value?.Redacted;
        return names is not null && names.Contains(ParameterName(parameterName));
    }

    /// <summary>
    /// Sets the description and omitted parameter names until the returned scope is disposed.
    /// </summary>
    public static IDisposable Describe(string? message, IEnumerable<string>? redact = null)
    {
        State? previous = current.Value;
        current.Value = new State(message, RedactedNames(redact));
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

    /// <summary>
    /// Restores the description captured before the current scope.
    /// </summary>
    internal static void Restore(State? previous) => current.Value = previous;
}
