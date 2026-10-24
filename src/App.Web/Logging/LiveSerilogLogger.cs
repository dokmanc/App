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
    /// <summary>
    /// Begins a logical logging scope.
    /// </summary>
    /// <typeparam name="TState">The scope state type.</typeparam>
    /// <param name="state">The scope state value.</param>
    /// <returns>
    /// Always <see langword="null"/> because this logger does not create nested scope objects.
    /// </returns>
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    /// <summary>
    /// Determines whether the requested level is enabled for the active Serilog pipeline.
    /// </summary>
    /// <param name="log level">The Microsoft logging level to evaluate.</param>
    /// <returns><see langword="true"/> when the level can be written; otherwise, <see langword="false"/>.</returns>
    public bool IsEnabled(LogLevel logLevel) =>
        logLevel != LogLevel.None && SerilogLog.Logger.IsEnabled(ToSerilogLevel(logLevel));

    /// <summary>
    /// Writes the formatted log message to Serilog when the requested level is enabled.
    /// </summary>
    /// <typeparam name="TState">The type of the log state object.</typeparam>
    /// <param name="log level">The Microsoft logging level for the event.</param>
    /// <param name="eventId">The event identifier associated with the message.</param>
    /// <param name="state">The structured state supplied by the caller.</param>
    /// <param name="exception">The related exception, if one exists.</param>
    /// <param name="formatter">The formatter used to build the final message text.</param>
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

    /// <summary>
    /// Maps a <see cref="log level"/> value to its equivalent <see cref="LogEventLevel"/>.
    /// </summary>
    /// <param name="log level">The Microsoft logging level value.</param>
    /// <returns>The mapped Serilog level.</returns>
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
