using App.Application.Abstractions;
using App.Application.Logging;
using App.Domain;
using Microsoft.Extensions.Logging;

namespace App.Application.Health;

/// <summary>
/// Coordinates database health checks and emits operational logs around health retrieval failures.
/// </summary>
public sealed class HealthService : IHealthService
{
    private readonly IHealthRepository repository;
    private readonly ILogger<HealthService> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="HealthService"/> class.
    /// </summary>
    /// <param name="repository">The repository supplied to the operation.</param>
    /// <param name="logger">The logger supplied to the operation.</param>
    public HealthService(IHealthRepository repository, ILogger<HealthService> logger)
    {
        this.repository = repository;
        this.logger = logger;
        logger.LogHere("HealthService initialized.");
    }

    /// <summary>
    /// Retrieves health status for each configured database store.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task<IReadOnlyList<DatabaseHealth>> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            this.logger.LogHere("Getting Health status");
            return await this.repository.CheckAllAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Database health check failed.");
            return
            [
                new DatabaseHealth(
                    Store: string.Empty,
                    Provider: string.Empty,
                    IsReachable: false,
                    CheckedAt: DateTimeOffset.UtcNow,
                    Message: ex.Message),
            ];
        }
    }
}
