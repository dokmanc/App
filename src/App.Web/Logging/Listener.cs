using Serilog.Core;
using Serilog.Events;

namespace App.Web.Logging;

/// <summary>
/// Bridges Serilog sink failures into the application failure logger.
/// </summary>
internal sealed class Listener : ILoggingFailureListener
{
    /// <summary>
    /// Handles sink failure callbacks and forwards details to fallback logging.
    /// </summary>
    /// <param name="sender">The sender supplied to the operation.</param>
    /// <param name="kind">The kind supplied to the operation.</param>
    /// <param name="message">The message supplied to the operation.</param>
    /// <param name="events">The events supplied to the operation.</param>
    /// <param name="exception">Exception to inspect.</param>
    public void OnLoggingFailed(
        object sender,
        LoggingFailureKind kind,
        string message,
        IReadOnlyCollection<LogEvent>? events,
        Exception? exception)
    {
        SplunkFailureLog.Write(exception?.Message ?? message, exception);
    }
}
