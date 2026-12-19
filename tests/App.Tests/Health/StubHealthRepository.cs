using App.Application.Abstractions;
using App.Domain;

namespace App.Tests.Health;

/// <summary>
/// Represents a stub health repository.
/// </summary>
/// <param name="health">The health supplied to the operation.</param>
internal sealed class StubHealthRepository(IReadOnlyList<DatabaseHealth> health) : IHealthRepository
{
    /// <summary>
    /// Runs check all.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    public Task<IReadOnlyList<DatabaseHealth>> CheckAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(health);
}
