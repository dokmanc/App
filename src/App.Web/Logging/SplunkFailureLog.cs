using Serilog.Core;
using Serilog.Debugging;
using Serilog.Events;
using Serilog.Formatting;
using Serilog.Parsing;
using App.Infrastructure.Logging;

namespace App.Web.Logging;

/// <summary>
/// Appends a Splunk collector failure to the JSON log. The sink does not write that failure itself.
/// </summary>
internal static class SplunkFailureLog
{
    private static readonly TimeSpan RepeatWindow = TimeSpan.FromMinutes(1);
    private static readonly object Gate = new();
    private static readonly ITextFormatter Formatter = new ExcludingLogPropertiesJsonFormatter([]);
    private static readonly MessageTemplate Template = new MessageTemplateParser().Parse("Splunk event collector failed: {FailureDetail}");
    private static readonly Listener FailureListener = new();

    private static LogFileRoller? roller;
    private static string? directory;
    private static string? lastDetail;
    private static DateTime lastWrittenUtc;
    private static int writing;

    /// <summary>
    /// Gets the sink listener.
    /// </summary>
    public static ILoggingFailureListener SinkListener => FailureListener;

    /// <summary>
    /// Executes attach.
    /// </summary>
    /// <param name="logFileRoller">The log file roller value.</param>
    /// <param name="logDirectory">The log directory value.</param>
    public static void Attach(LogFileRoller logFileRoller, string logDirectory)
    {
        ArgumentNullException.ThrowIfNull(logFileRoller);

        lock (Gate)
        {
            roller = logFileRoller;
            directory = logDirectory;
            SelfLog.Enable(WriteDiagnostic);
        }
    }

    /// <summary>
    /// Executes close.
    /// </summary>
    public static void Close()
    {
        lock (Gate)
        {
            SelfLog.Disable();
            roller = null;
            directory = null;
        }
    }

    /// <summary>
    /// Executes report.
    /// </summary>
    /// <param name="detail">The detail value.</param>
    public static void Report(string detail)
    {
        Write(detail, null);
    }

    /// <summary>
    /// Executes write diagnostic.
    /// </summary>
    /// <param name="message">The message value.</param>
    private static void WriteDiagnostic(string message)
    {
        string detail = message;
        int space = message.IndexOf(' ');

        if (space > 0 && char.IsDigit(message[0]))
        {
            detail = message[(space + 1)..];
        }

        Write(detail, null);
    }

    /// <summary>
    /// Executes write.
    /// </summary>
    /// <param name="detail">The detail value.</param>
    /// <param name="exception">The exception value.</param>
    private static void Write(string detail, Exception? exception)
    {
        if (Interlocked.CompareExchange(ref writing, 1, 0) != 0)
        {
            return;
        }

        try
        {
            LogFileRoller? currentRoller;
            string? currentDirectory;

            lock (Gate)
            {
                if (roller is null || directory is null ||
                    (detail == lastDetail && DateTime.UtcNow - lastWrittenUtc < RepeatWindow))
                {
                    return;
                }

                lastDetail = detail;
                lastWrittenUtc = DateTime.UtcNow;
                currentRoller = roller;
                currentDirectory = directory;
            }

            LogEventProperty detailProperty = new("FailureDetail", new ScalarValue(detail));
            LogEvent logEvent = new(DateTimeOffset.Now, LogEventLevel.Error, exception, Template, [detailProperty]);
            string path = Path.Combine(currentDirectory, currentRoller.ResolveKey(DateTime.Now));

            using FileStream stream = new(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
            using StreamWriter writer = new(stream);
            Formatter.Format(logEvent, writer);
            writer.Flush();
        }
        catch (Exception)
        {
            // The sink calls this from its failure handler. Letting the exception out abandons the batch.
        }
        finally
        {
            Interlocked.Exchange(ref writing, 0);
        }
    }

    /// <summary>
    /// Bridges Serilog sink failures into the application failure logger.
    /// </summary>
    private sealed class Listener : ILoggingFailureListener
    {
        /// <summary>
        /// Executes on logging failed.
        /// </summary>
        /// <param name="sender">The sender value.</param>
        /// <param name="kind">The kind value.</param>
        /// <param name="message">The message value.</param>
        /// <param name="events">The events value.</param>
        /// <param name="exception">The exception value.</param>
        public void OnLoggingFailed(
            object sender,
            LoggingFailureKind kind,
            string message,
            IReadOnlyCollection<LogEvent>? events,
            Exception? exception)
        {
            Write(exception?.Message ?? message, exception);
        }
    }
}
