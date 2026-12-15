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
