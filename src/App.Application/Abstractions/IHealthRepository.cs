using App.Domain;

namespace App.Application.Abstractions;

/// <summary>
/// Defines the contract for health repository.
/// </summary>
public interface IHealthRepository
{
    /// <summary>
    /// Runs check all.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    Task<IReadOnlyList<DatabaseHealth>> CheckAllAsync(CancellationToken cancellationToken = default);
}
