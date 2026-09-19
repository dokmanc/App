using App.Domain;

namespace App.Application.Health;

public interface IHealthService
{
    Task<IReadOnlyList<DatabaseHealth>> GetStatusAsync(CancellationToken cancellationToken = default);
}
