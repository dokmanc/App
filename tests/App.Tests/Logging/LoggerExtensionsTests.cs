using App.Application.Logging;
using Microsoft.Extensions.Logging;

namespace App.Tests.Logging;

public class LoggerExtensionsTests
{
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

    [Fact]
    public async Task LogHere_NamesTheAsyncMethodThatCalledIt()
    {
        CaptureLogger logger = new();

        await LogFromAsync(logger);

        Assert.Equal("ready", logger.Formatted);
        Assert.Equal(nameof(LogFromAsync), ScopeValue(logger, "CallerMethod"));
    }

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
