using System.Data.Common;

namespace App.Infrastructure.Data;

public interface IDbConnectionFactory
{
    string StoreName { get; }

    string Provider { get; }

    Task<DbConnection> OpenConnectionAsync(CancellationToken cancellationToken = default);
}
