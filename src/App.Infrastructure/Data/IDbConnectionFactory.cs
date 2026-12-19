using System.Data.Common;

namespace App.Infrastructure.Data;

/// <summary>
/// Defines the contract for db connection factory.
/// </summary>
public interface IDbConnectionFactory
{
    /// <summary>
    /// Gets the store name.
    /// </summary>
    string StoreName { get; }

    /// <summary>
    /// Gets the provider.
    /// </summary>
    string Provider { get; }

    /// <summary>
    /// Opens connection.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    Task<DbConnection> OpenConnectionAsync(CancellationToken cancellationToken = default);
}
