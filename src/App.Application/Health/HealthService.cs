using Microsoft.Extensions.Logging;
using RazorApp.Application.Abstractions;
using RazorApp.Domain;

namespace RazorApp.Application.Health;

public sealed class HealthService : IHealthService
{
    private readonly IHealthRepository _repository;
    private readonly ILogger<HealthService> _logger;

    public HealthService(IHealthRepository repository, ILogger<HealthService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<DatabaseHealth> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _repository.CheckAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Oracle health check failed.");
            return new DatabaseHealth(false, DateTimeOffset.UtcNow, ex.Message);
        }
    }
}
