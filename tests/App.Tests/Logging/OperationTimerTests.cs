using System.Text.RegularExpressions;
using App.Application.Logging;
using Microsoft.Extensions.Logging;

namespace App.Tests.Logging;

/// <summary>
/// Tests operation timer behavior.
/// </summary>
public partial class OperationTimerTests
{
    /// <summary>
    /// Verifies that <c>Stop</c> logs the start and the stop with the same timer.
    /// </summary>
    [Fact]
    public void Stop_LogsTheStartAndTheStopWithTheSameTimer()
    {
        CaptureLogger logger = new();

        using OperationTimer timer = new(logger, "Getting health status");
        timer.Stop();

        Assert.Equal(2, logger.EntryCount);
        Assert.Matches(@"^Timer with ID [0-9a-f]{8} Started: Getting health status\.$", logger.Messages[0]);
        Assert.Matches(@"^Timer with ID [0-9a-f]{8} Stopped: Getting health status finished in \d+ ms\.$", logger.Messages[1]);
        Assert.Equal(TimerId(logger.Messages[0]), TimerId(logger.Messages[1]));

        List<string> methods = ScopeValues(logger, "CallerMethod");
        List<string> lines = ScopeValues(logger, "CallerLine");

        Assert.Equal(2, methods.Count);
        Assert.All(methods, method => Assert.Equal(nameof(Stop_LogsTheStartAndTheStopWithTheSameTimer), method));
        Assert.Equal(2, lines.Count);
        Assert.NotEqual(lines[0], lines[1]);
        Assert.EndsWith("OperationTimerTests.cs", ScopeValue(logger, "CallerFile"));
    }

    /// <summary>
    /// Verifies that <c>Stop</c> names the async method that started it.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task Stop_NamesTheAsyncMethodThatStartedIt()
    {
        CaptureLogger logger = new();

        await TimeFromAsync(logger);

        Assert.Matches(@"^Timer with ID [0-9a-f]{8} Started: Loading rates\.$", logger.Messages[0]);
        Assert.Matches(@"^Timer with ID [0-9a-f]{8} Stopped: Loading rates finished in \d+ ms\.$", logger.Messages[1]);
        Assert.Equal(TimerId(logger.Messages[0]), TimerId(logger.Messages[1]));
        Assert.All(
            ScopeValues(logger, "CallerMethod"),
            method => Assert.Equal(nameof(TimeFromAsync), method));
    }

    /// <summary>
    /// Verifies that notes when stop was not called.
    /// </summary>
    [Fact]
    public void Dispose_NotesWhenStopWasNotCalled()
    {
        CaptureLogger logger = new();

        using (new OperationTimer(logger, "Saving rates"))
        {
        }

        Assert.Equal(2, logger.EntryCount);
        Assert.Matches(@"^Timer with ID [0-9a-f]{8} Started: Saving rates\.$", logger.Messages[0]);

        Assert.Matches(
            @"^Timer with ID [0-9a-f]{8} Stopped: Saving rates finished in \d+ ms\. The timer left scope without Stop\.$",
            logger.Messages[1]);

        Assert.Equal(TimerId(logger.Messages[0]), TimerId(logger.Messages[1]));
        Assert.NotEqual(ScopeValues(logger, "CallerLine")[0], ScopeValues(logger, "CallerLine")[1]);
        Assert.Equal(nameof(Dispose_NotesWhenStopWasNotCalled), ScopeValue(logger, "CallerMethod"));
    }

    /// <summary>
    /// Verifies that <c>Stop</c> logs once when disposed afterward.
    /// </summary>
    [Fact]
    public void Stop_LogsOnceWhenDisposedAfterward()
    {
        CaptureLogger logger = new();

        using (OperationTimer timer = new(logger, "Saving rates"))
        {
            timer.Stop();
        }

        Assert.Equal(2, logger.EntryCount);
        Assert.Matches(@"^Timer with ID [0-9a-f]{8} Stopped: Saving rates finished in \d+ ms\.$", logger.Formatted);
    }

    /// <summary>
    /// Verifies that records the start and stop times.
    /// </summary>
    [Fact]
    public void Stop_RecordsTheStartAndStopTimes()
    {
        CaptureLogger logger = new();
        DateTimeOffset before = DateTimeOffset.UtcNow;

        using OperationTimer timer = new(logger, "Saving rates");

        Assert.Null(timer.StoppedAt);
        Assert.InRange(timer.StartedAt, before, DateTimeOffset.UtcNow);

        DateTimeOffset started = timer.StartedAt;
        timer.Stop();
        DateTimeOffset? stopped = timer.StoppedAt;

        Assert.Equal(started, timer.StartedAt);
        Assert.NotNull(stopped);
        Assert.InRange(stopped.Value, started, DateTimeOffset.UtcNow);

        timer.Stop();

        Assert.Equal(stopped, timer.StoppedAt);
    }

    /// <summary>
    /// Verifies that second call does not log again.
    /// </summary>
    [Fact]
    public void Stop_SecondCallDoesNotLogAgain()
    {
        CaptureLogger logger = new();
        using OperationTimer timer = new(logger, "Saving rates");

        timer.Stop();
        timer.Stop();

        Assert.Equal(2, logger.EntryCount);
    }

    /// <summary>
    /// Verifies that <c>Constructor</c> starts the clock before stop.
    /// </summary>
    [Fact]
    public void Constructor_StartsTheClockBeforeStop()
    {
        CaptureLogger logger = new();
        using OperationTimer timer = new(logger, "Waiting");

        Thread.Sleep(50);
        timer.Stop();

        Match match = FinishedDuration().Match(logger.Formatted!);

        Assert.True(match.Success);
        Assert.True(long.Parse(match.Groups[1].Value) >= 15);
    }

    [GeneratedRegex(@"finished in (\d+) ms\.")]
    private static partial Regex FinishedDuration();

    [GeneratedRegex("Timer with ID ([0-9a-f]{8})")]
    private static partial Regex TimerIdPattern();

    private static async Task TimeFromAsync(ILogger logger)
    {
        using OperationTimer timer = new(logger, "Loading rates");

        await Task.CompletedTask;
        timer.Stop();
    }

    private static string TimerId(string message)
    {
        Match match = TimerIdPattern().Match(message);
        return match.Groups[1].Value;
    }

    private static string? ScopeValue(CaptureLogger logger, string key) =>
        logger.Scope.FirstOrDefault(pair => pair.Key == key).Value?.ToString();

    private static List<string> ScopeValues(CaptureLogger logger, string key)
    {
        List<string> values = [];

        foreach (KeyValuePair<string, object> pair in logger.Scope)
        {
            if (pair.Key == key)
            {
                values.Add(pair.Value.ToString()!);
            }
        }

        return values;
    }
}
