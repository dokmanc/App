using App.Application.Logging;
using Microsoft.Extensions.Logging;

namespace App.Tests.Logging;

/// <summary>
/// Tests logger extensions behavior.
/// </summary>
public class LoggerExtensionsTests
{
    /// <summary>
    /// Verifies that <c>LogHere</c> fills template holes and records caller.
    /// </summary>
    [Fact]
    public void LogHere_FillsTemplateHolesAndRecordsCaller()
    {
        CaptureLogger logger = new();

        logger.LogHere("Getting Health status at {time}...", "10:15");

        Assert.Equal("Getting Health status at 10:15...", logger.Formatted);
        Assert.Equal("LogHere_FillsTemplateHolesAndRecordsCaller", ScopeValue(logger, "CallerMethod"));
        Assert.Contains("LoggerExtensionsTests.cs", ScopeValue(logger, "CallerFile"), StringComparison.OrdinalIgnoreCase);
        Assert.True(int.Parse(ScopeValue(logger, "CallerLine")!) > 0);
    }

    /// <summary>
    /// Verifies that <c>LogHere</c> names the async method that called it.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task LogHere_NamesTheAsyncMethodThatCalledIt()
    {
        CaptureLogger logger = new();

        await LogFromAsync(logger);

        Assert.Equal("ready", logger.Formatted);
        Assert.Equal(nameof(LogFromAsync), ScopeValue(logger, "CallerMethod"));
    }

    /// <summary>
    /// Verifies that plain message has no holes.
    /// </summary>
    [Fact]
    public void LogHere_PlainMessageHasNoHoles()
    {
        CaptureLogger logger = new();

        logger.LogHere("HealthService initialized.");

        Assert.Equal("HealthService initialized.", logger.Formatted);
        Assert.Equal(nameof(LogHere_PlainMessageHasNoHoles), ScopeValue(logger, "CallerMethod"));
    }

    private static async Task LogFromAsync(ILogger logger)
    {
        logger.LogHere("ready");
        await Task.CompletedTask;
    }

    private static string? ScopeValue(CaptureLogger logger, string key) =>
        logger.Scope.FirstOrDefault(pair => pair.Key == key).Value?.ToString();
}
