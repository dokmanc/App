using Microsoft.Extensions.Logging;

namespace App.Tests.Logging;

internal sealed class CaptureLogger : ILogger
{
    public string? Formatted { get; private set; }

    public List<string> Messages { get; } = [];

    public int EntryCount { get; private set; }

    public List<KeyValuePair<string, object>> Scope { get; } = [];

    public IDisposable BeginScope<TState>(TState state)
        where TState : notnull
    {
        if (state is IEnumerable<KeyValuePair<string, object>> pairs)
        {
            Scope.AddRange(pairs);
        }

        return NullScope.Instance;
    }

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        EntryCount++;
        string text = formatter(state, exception);
        Formatted = text;
        Messages.Add(text);
    }
}
