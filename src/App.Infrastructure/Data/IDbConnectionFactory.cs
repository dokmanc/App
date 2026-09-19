using System.Data;

namespace RazorApp.Infrastructure.Data;

public interface IDbConnectionFactory
{
    Task<IDbConnection> OpenConnectionAsync(CancellationToken cancellationToken = default);
}
