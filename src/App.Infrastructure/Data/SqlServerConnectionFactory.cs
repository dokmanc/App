using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace App.Infrastructure.Data;

public sealed class SqlServerConnectionFactory : IDbConnectionFactory
{
    private readonly string _storeName;
    private readonly string? _connectionString;
    private readonly ILoggerFactory _loggerFactory;

    public SqlServerConnectionFactory(
        string storeName,
        string? connectionString,
        ILoggerFactory loggerFactory)
    {
        _storeName = storeName;
        _connectionString = connectionString;
        _loggerFactory = loggerFactory;
    }

    public string StoreName => _storeName;

    public string Provider => DatabaseProviders.SqlClient;

    public string HealthProbeSql => "SELECT @probe";

    public async Task<IDbConnection> OpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            throw new InvalidOperationException(
                $"SQL Server connection string is not configured. Set Databases:{_storeName}:ConnectionString in appsettings or user secrets.");
        }

        var sqlConnection = new SqlConnection(_connectionString);
        var connection = new LoggingDbConnection(
            sqlConnection,
            _loggerFactory.CreateLogger(typeof(LoggingDbConnection).FullName!));

        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
