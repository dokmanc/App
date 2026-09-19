using App.Domain;

namespace App.Application.Abstractions;

public interface IHealthRepository
{
    Task<IReadOnlyList<DatabaseHealth>> CheckAllAsync(CancellationToken cancellationToken = default);
}
