using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace App.Infrastructure.Data;

/// <summary>
/// Creates and opens SQL Server connections for a named store while applying application command-logging wrappers.
/// </summary>
public sealed class SqlServerConnectionFactory : IDbConnectionFactory
{
    private readonly string storeName;
    private readonly string? connectionString;
    private readonly ILoggerFactory loggerFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="SqlServerConnectionFactory"/> class.
    /// </summary>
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
    /// Gets the store name.
    /// </summary>
    public string StoreName => this.storeName;

    /// <summary>
    /// Gets the provider.
    /// </summary>
    public string Provider => DatabaseProviders.SqlClient;

    /// <summary>     /// Executes open connection async.     /// </summary>
    public async Task<IDbConnection> OpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(this.connectionString))
        {
            throw new InvalidOperationException(
                $"SQL Server connection string is not configured. Set Databases:{this.storeName}:ConnectionString in appsettings or user secrets.");
        }

        SqlConnection sqlConnection = new(this.connectionString);

        LoggingDbConnection connection = new(
            sqlConnection,
            this.loggerFactory.CreateLogger(typeof(LoggingDbConnection).FullName!));

        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
