using App.Application.Abstractions;
using App.Application.Health;
using App.Domain;
using Microsoft.Extensions.Logging.Abstractions;

namespace App.Tests.Health;

public class HealthServiceTests
{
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

    private sealed class StubHealthRepository(IReadOnlyList<DatabaseHealth> health) : IHealthRepository
    {
        public Task<IReadOnlyList<DatabaseHealth>> CheckAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(health);
    }

    private sealed class ThrowingHealthRepository : IHealthRepository
    {
        public Task<IReadOnlyList<DatabaseHealth>> CheckAllAsync(CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("db fail");
    }
}
