using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;

namespace App.Application.Logging;

/// <summary>
/// Measures one operation and writes two <see cref="LoggerExtensions.LogHere(ILogger, string, object?[])"/> entries.
/// The start entry records the caller that created the timer. The stop entry records the caller that ended it, repeats the same timer id, and includes the elapsed time.
/// </summary>
public sealed class OperationTimer : IDisposable
{
    private readonly ILogger logger;

    private readonly string message;

    private readonly string timerId;

    private readonly Stopwatch stopwatch;

    private bool completed;

    /// <summary>
    /// Initializes a new instance of the <see cref="OperationTimer"/> class.
    /// It starts timing <paramref name="message"/> and writes the start entry.
    /// </summary>
    /// <param name="logger">
    /// The <see cref="ILogger"/> that receives the start and stop entries.
    /// </param>
    /// <param name="message">
    /// What this timer is measuring.
    /// </param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public OperationTimer(ILogger logger, string message)
    {
        this.logger = logger;
        this.message = message;
        this.timerId = Guid.NewGuid().ToString("N")[..8];
        this.StartedAt = DateTimeOffset.UtcNow;
        this.stopwatch = Stopwatch.StartNew();

        this.logger.LogHere(
            new StackFrame(1, true),
            "Timer with ID {timerId} Started: {message:l}.", // {NOTE} unfiled/pW3dja6Zjm3ntmDRRTGq3X.md {EDIT} {DELETE}
            this.timerId,
            this.message);
    }

    /// <summary>
    /// Gets the UTC <see cref="DateTimeOffset"/> when this timer started.
    /// </summary>
    public DateTimeOffset StartedAt { get; private set; }

    /// <summary>
    /// Gets the UTC <see cref="DateTimeOffset"/> when this timer stopped.
    /// The value is <see langword="null"/> until <see cref="Stop"/> or <see cref="Dispose"/> runs.
    /// </summary>
    public DateTimeOffset? StoppedAt { get; private set; }

    /// <summary>
    /// Stops the timer and logs a deliberate completion for the caller of this method.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void Stop()
    {
        this.Complete(leftScope: false, new StackFrame(1, true));
    }

    /// <summary>
    /// Stops the timer when the using block ends.
    /// Logs only when <see cref="Stop"/> was not called, and notes that the timer left scope.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void Dispose()
    {
        this.Complete(leftScope: true, new StackFrame(1, true));
    }

    /// <summary>
    /// Writes the stop entry once, using the caller frame captured at the end of the timer.
    /// </summary>
    /// <param name="leftScope">
    /// <see langword="true"/> when <see cref="Dispose"/> is closing a timer that <see cref="Stop"/> did not close.
    /// </param>
    /// <param name="end">
    /// The <see cref="StackFrame"/> recorded at <see cref="Stop"/> or <see cref="Dispose"/>.
    /// </param>
    private void Complete(bool leftScope, StackFrame end)
    {
        if (this.completed)
        {
            return;
        }

        this.completed = true;
        this.stopwatch.Stop();
        this.StoppedAt = DateTimeOffset.UtcNow;

        long elapsedMs = this.stopwatch.ElapsedMilliseconds;

        string template = leftScope
            ? "Timer with ID {timerId} Stopped: {message:l} finished in {elapsedMs} ms. The timer left scope without Stop."
            : "Timer with ID {timerId} Stopped: {message:l} finished in {elapsedMs} ms.";

        this.logger.LogHere(end, template, this.timerId, this.message, elapsedMs);
    }
}
