using RazorApp.Domain;

namespace RazorApp.Application.Health;

public interface IHealthService
{
    Task<DatabaseHealth> GetStatusAsync(CancellationToken cancellationToken = default);
}
