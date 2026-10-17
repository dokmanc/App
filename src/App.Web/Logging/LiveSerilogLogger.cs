using Microsoft.Extensions.Logging;
using Serilog.Events;
using SerilogLog = Serilog.Log;

namespace App.Web.Logging;

/// <summary>
/// Writes to <see cref="Serilog.Log.Logger"/> when a message is logged.
/// UseSerilog cannot resolve <see cref="ILoggerFactory"/>: that factory is the logger still being built.
/// </summary>
internal sealed class LiveSerilogLogger<T> : ILogger
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) =>
        logLevel != LogLevel.None && SerilogLog.Logger.IsEnabled(ToSerilogLevel(logLevel));

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel))
        {
            return;
        }

        SerilogLog.ForContext<T>().Write(
            ToSerilogLevel(logLevel),
            exception,
            "{Message:l}",
            formatter(state, exception));
    }

    private static LogEventLevel ToSerilogLevel(LogLevel logLevel) => logLevel switch
    {
        LogLevel.Trace => LogEventLevel.Verbose,
        LogLevel.Debug => LogEventLevel.Debug,
        LogLevel.Information => LogEventLevel.Information,
        LogLevel.Warning => LogEventLevel.Warning,
        LogLevel.Error => LogEventLevel.Error,
        LogLevel.Critical => LogEventLevel.Fatal,
        _ => LogEventLevel.Information
    };
}
