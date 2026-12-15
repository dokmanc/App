using System.Text.RegularExpressions;
using App.Application.Logging;
using Microsoft.Extensions.Logging;

namespace App.Tests.Logging;

public class OperationTimerTests
{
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

    [Fact]
    public void Stop_SecondCallDoesNotLogAgain()
    {
        CaptureLogger logger = new();
        using OperationTimer timer = new(logger, "Saving rates");

        timer.Stop();
        timer.Stop();

        Assert.Equal(2, logger.EntryCount);
    }

    [Fact]
    public void Constructor_StartsTheClockBeforeStop()
    {
        CaptureLogger logger = new();
        using OperationTimer timer = new(logger, "Waiting");

        Thread.Sleep(50);
        timer.Stop();

        Match match = Regex.Match(logger.Formatted!, @"finished in (\d+) ms\.");

        Assert.True(match.Success);
        Assert.True(long.Parse(match.Groups[1].Value) >= 15);
    }

    private static async Task TimeFromAsync(ILogger logger)
    {
        using OperationTimer timer = new(logger, "Loading rates");

        await Task.CompletedTask;
        timer.Stop();
    }

    private static string TimerId(string message)
    {
        Match match = Regex.Match(message, "Timer with ID ([0-9a-f]{8})");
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
