using Microsoft.Extensions.Logging;

namespace App.Tests.Logging;

/// <summary>
/// Represents a capture logger.
/// </summary>
internal sealed class CaptureLogger : ILogger
{
    /// <summary>
    /// Gets the formatted.
    /// </summary>
    public string? Formatted { get; private set; }

    /// <summary>
    /// Gets the messages.
    /// </summary>
    public List<string> Messages { get; } = [];

    /// <summary>
    /// Gets the entry count.
    /// </summary>
    public int EntryCount { get; private set; }

    /// <summary>
    /// Gets the scope.
    /// </summary>
    public List<KeyValuePair<string, object>> Scope { get; } = [];

    /// <summary>
    /// Begins a logging scope.
    /// </summary>
    /// <typeparam name="TState">The type used for t state.</typeparam>
    /// <param name="state">The state supplied to the operation.</param>
    /// <returns>The result of begin scope.</returns>
    public IDisposable BeginScope<TState>(TState state)
        where TState : notnull
    {
        if (state is IEnumerable<KeyValuePair<string, object>> pairs)
        {
            this.Scope.AddRange(pairs);
        }

        return NullScope.Instance;
    }

    /// <summary>
    /// Determines whether this value is enabled.
    /// </summary>
    /// <param name="logLevel">The log level supplied to the operation.</param>
    /// <returns>Whether the condition is satisfied.</returns>
    public bool IsEnabled(LogLevel logLevel) => true;

    /// <summary>
    /// Writes the log entry.
    /// </summary>
    /// <typeparam name="TState">The type used for t state.</typeparam>
    /// <param name="logLevel">The log level supplied to the operation.</param>
    /// <param name="eventId">The event id supplied to the operation.</param>
    /// <param name="state">The state supplied to the operation.</param>
    /// <param name="exception">Exception to inspect.</param>
    /// <param name="formatter">The formatter supplied to the operation.</param>
    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        this.EntryCount++;
        string text = formatter(state, exception);
        this.Formatted = text;
        this.Messages.Add(text);
    }
}
