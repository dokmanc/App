using Microsoft.Extensions.Logging;
using App.Application.Abstractions;
using App.Domain;
using App.Application.Logging;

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
    public HealthService(IHealthRepository repository, ILogger<HealthService> logger)
    {
        this.repository = repository;
        this.logger = logger;
        logger.LogHere("HealthService initialized.");
    }

    /// <summary>
    /// Retrieves health status for each configured database store.
    /// </summary>
    public async Task<IReadOnlyList<DatabaseHealth>> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        try
        {            
            logger.LogHere("Getting Health status");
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
                    Message: ex.Message)
            ];
        }
    }
}
