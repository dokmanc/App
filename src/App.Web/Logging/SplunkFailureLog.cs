using App.Infrastructure.Logging;
using Serilog.Core;
using Serilog.Debugging;
using Serilog.Events;
using Serilog.Formatting;
using Serilog.Parsing;

namespace App.Web.Logging;

/// <summary>
/// Appends a Splunk collector failure to the JSON log. The sink does not write that failure itself.
/// </summary>
internal static class SplunkFailureLog
{
    private static readonly TimeSpan repeatWindow = TimeSpan.FromMinutes(1);

    private static readonly Lock gate = new();

    private static readonly ITextFormatter formatter = new ExcludingLogPropertiesJsonFormatter([]);

    private static readonly MessageTemplate template = new MessageTemplateParser().Parse("Splunk event collector failed: {FailureDetail}");

    private static readonly Listener failureListener = new();

    private static LogFileRoller? roller;

    private static string? directory;

    private static string? lastDetail;

    private static DateTime lastWrittenUtc;

    private static int writing;

    /// <summary>
    /// Gets the sink listener used by this component.
    /// </summary>
    public static ILoggingFailureListener SinkListener => failureListener;

    /// <summary>
    /// Attaches log-file diagnostics to Splunk sink failure callbacks.
    /// </summary>
    /// <param name="logFileRoller">The log file roller supplied to the operation.</param>
    /// <param name="logDirectory">The log directory supplied to the operation.</param>
    public static void Attach(LogFileRoller logFileRoller, string logDirectory)
    {
        ArgumentNullException.ThrowIfNull(logFileRoller);

        lock (gate)
        {
            roller = logFileRoller;
            directory = logDirectory;
            SelfLog.Enable(WriteDiagnostic);
        }
    }

    /// <summary>
    /// Clears shared sink-failure state during shutdown.
    /// </summary>
    public static void Close()
    {
        lock (gate)
        {
            SelfLog.Disable();
            roller = null;
            directory = null;
        }
    }

    /// <summary>
    /// Records a sink failure message and writes it to the fallback log path.
    /// </summary>
    /// <param name="detail">The detail supplied to the operation.</param>
    /// <param name="exception">Exception associated with the operation, when available.</param>
    public static void Report(string detail, Exception? exception = null)
    {
        Write(detail, exception);
    }

    /// <summary>
    /// Writes a fallback log entry describing the sink failure.
    /// </summary>
    /// <param name="detail">The detail supplied to the operation.</param>
    /// <param name="exception">Exception associated with the operation, when available.</param>
    internal static void Write(string detail, Exception? exception)
    {
        if (Interlocked.CompareExchange(ref writing, 1, 0) != 0)
        {
            return;
        }

        try
        {
            LogFileRoller? currentRoller;
            string? currentDirectory;

            lock (gate)
            {
                if (roller is null || directory is null ||
                    (detail == lastDetail && DateTime.UtcNow - lastWrittenUtc < repeatWindow))
                {
                    return;
                }

                lastDetail = detail;
                lastWrittenUtc = DateTime.UtcNow;
                currentRoller = roller;
                currentDirectory = directory;
            }

            LogEventProperty detailProperty = new("FailureDetail", new ScalarValue(detail));
            LogEvent logEvent = new(DateTimeOffset.Now, LogEventLevel.Error, exception, template, [detailProperty]);
            string path = Path.Combine(currentDirectory, currentRoller.ResolveKey(DateTime.Now));

            using FileStream stream = new(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
            using StreamWriter writer = new(stream);
            formatter.Format(logEvent, writer);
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
    /// Writes a diagnostic warning through Serilog self-log when fallback logging fails.
    /// </summary>
    /// <param name="message">The message supplied to the operation.</param>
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
}
