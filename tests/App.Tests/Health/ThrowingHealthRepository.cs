using App.Application.Abstractions;
using App.Domain;

namespace App.Tests.Health;

/// <summary>
/// Represents a throwing health repository.
/// </summary>
internal sealed class ThrowingHealthRepository : IHealthRepository
{
    /// <summary>
    /// Runs check all.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    public Task<IReadOnlyList<DatabaseHealth>> CheckAllAsync(CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("db fail");
}
