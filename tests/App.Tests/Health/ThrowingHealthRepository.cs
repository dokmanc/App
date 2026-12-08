using App.Application.Abstractions;
using App.Domain;

namespace App.Tests.Health;

internal sealed class ThrowingHealthRepository : IHealthRepository
{
    public Task<IReadOnlyList<DatabaseHealth>> CheckAllAsync(CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("db fail");
}
