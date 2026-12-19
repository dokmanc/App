using System.Data.Common;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace App.Infrastructure.Data;

/// <summary>
/// Creates and opens SQL Server connections for a named store while applying application command-logging wrappers.
/// </summary>
public sealed class SqlServerConnectionFactory : IDbConnectionFactory
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SqlServerConnectionFactory"/> class.
    /// </summary>
    /// <param name="storeName">The store name supplied to the operation.</param>
    /// <param name="connectionString">The connection string supplied to the operation.</param>
    /// <param name="loggerFactory">The logger factory supplied to the operation.</param>
    public SqlServerConnectionFactory(
        string storeName,
        string? connectionString,
        ILoggerFactory loggerFactory)
    {
        this.storeName = storeName;
        this.connectionString = connectionString;
        this.loggerFactory = loggerFactory;
    }

    /// <summary>
    /// Gets the store name used by this component.
    /// </summary>
    public string StoreName => this.storeName;

    /// <summary>
    /// Gets the provider used by this component.
    /// </summary>
    public string Provider => DatabaseProviders.SqlClient;

    /// <summary>
    /// Opens a database connection for the configured store.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task<DbConnection> OpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(this.connectionString))
        {
            throw new InvalidOperationException(
                $"SQL Server connection string is not configured. Set Databases:{this.storeName}:ConnectionString in appsettings or user secrets.");
        }

        SqlConnection sqlConnection = new(this.connectionString);

        LoggingDbConnection loggingDbConnection = new(
            sqlConnection,
            this.storeName,
            this.loggerFactory.CreateLogger(typeof(LoggingDbConnection).FullName!));

        await loggingDbConnection.OpenAsync(cancellationToken);
        return loggingDbConnection;
    }

    private readonly string storeName;

    private readonly string? connectionString;

    private readonly ILoggerFactory loggerFactory;
}
