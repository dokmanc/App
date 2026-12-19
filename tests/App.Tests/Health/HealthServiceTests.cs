using App.Application.Health;
using App.Domain;
using Microsoft.Extensions.Logging.Abstractions;

namespace App.Tests.Health;

/// <summary>
/// Tests health service behavior.
/// </summary>
public class HealthServiceTests
{
    /// <summary>
    /// Verifies that <c>GetStatusAsync</c> returns repository results.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task GetStatusAsync_ReturnsRepositoryResults()
    {
        DateTimeOffset checkedAt = new(2026, 10, 20, 9, 15, 0, TimeSpan.Zero);
        DatabaseHealth expected = new("Primary", "SqlServer", true, checkedAt, "ok");
        HealthService service = new(new StubHealthRepository([expected]), NullLogger<HealthService>.Instance);

        IReadOnlyList<DatabaseHealth> result = await service.GetStatusAsync();

        DatabaseHealth single = Assert.Single(result);
        Assert.Equal(expected, single);
    }

    /// <summary>
    /// Verifies that <c>GetStatusAsync</c> returns fallback entry when repository throws.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task GetStatusAsync_ReturnsFallbackEntryWhenRepositoryThrows()
    {
        HealthService service = new(new ThrowingHealthRepository(), NullLogger<HealthService>.Instance);
        IReadOnlyList<DatabaseHealth> result = await service.GetStatusAsync();

        DatabaseHealth single = Assert.Single(result);
        Assert.Equal(string.Empty, single.Store);
        Assert.Equal(string.Empty, single.Provider);
        Assert.False(single.IsReachable);
        Assert.Contains("db fail", single.Message, StringComparison.OrdinalIgnoreCase);
    }
}
