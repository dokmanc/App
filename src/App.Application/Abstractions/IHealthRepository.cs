using RazorApp.Domain;

namespace RazorApp.Application.Abstractions;

public interface IHealthRepository
{
    Task<DatabaseHealth> CheckAsync(CancellationToken cancellationToken = default);
}
