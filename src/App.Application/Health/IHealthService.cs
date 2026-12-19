using App.Domain;

namespace App.Application.Health;

/// <summary>
/// Defines the contract for health service.
/// </summary>
public interface IHealthService
{
    /// <summary>
    /// Gets status.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    Task<IReadOnlyList<DatabaseHealth>> GetStatusAsync(CancellationToken cancellationToken = default);
}
