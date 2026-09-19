using System.Data;

namespace App.Infrastructure.Data;

public interface IDbConnectionFactory
{
    string StoreName { get; }

    string Provider { get; }

    Task<IDbConnection> OpenConnectionAsync(CancellationToken cancellationToken = default);
}
