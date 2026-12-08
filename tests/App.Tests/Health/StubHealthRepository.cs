using App.Application.Abstractions;
using App.Domain;

namespace App.Tests.Health;

internal sealed class StubHealthRepository(IReadOnlyList<DatabaseHealth> health) : IHealthRepository
{
    public Task<IReadOnlyList<DatabaseHealth>> CheckAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(health);
}
