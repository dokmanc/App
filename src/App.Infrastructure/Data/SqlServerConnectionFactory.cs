using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace App.Infrastructure.Data;

public sealed class SqlServerConnectionFactory : IDbConnectionFactory
{
    private readonly string storeName;
    private readonly string? connectionString;
    private readonly ILoggerFactory loggerFactory;

    public SqlServerConnectionFactory(
        string storeName,
        string? connectionString,
        ILoggerFactory loggerFactory)
    {
        this.storeName = storeName;
        this.connectionString = connectionString;
        this.loggerFactory = loggerFactory;
    }

    public string StoreName => this.storeName;

    public string Provider => DatabaseProviders.SqlClient;

    public async Task<IDbConnection> OpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(this.connectionString))
        {
            throw new InvalidOperationException(
                $"SQL Server connection string is not configured. Set Databases:{this.storeName}:ConnectionString in appsettings or user secrets.");
        }

        var sqlConnection = new SqlConnection(this.connectionString);
        
        var connection = new LoggingDbConnection(
            sqlConnection,
            this.loggerFactory.CreateLogger(typeof(LoggingDbConnection).FullName!));

        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
