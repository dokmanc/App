using System.Data;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;

namespace App.Infrastructure.Data;

public sealed class OracleConnectionFactory : IDbConnectionFactory
{
    private readonly string _storeName;
    private readonly string? _connectionString;
    private readonly ILoggerFactory _loggerFactory;

    public OracleConnectionFactory(
        string storeName,
        string? connectionString,
        ILoggerFactory loggerFactory)
    {
        _storeName = storeName;
        _connectionString = connectionString;
        _loggerFactory = loggerFactory;
    }

    public string StoreName => _storeName;

    public string Provider => DatabaseProviders.Oracle;

    public string HealthProbeSql => "SELECT :probe FROM dual";

    public async Task<IDbConnection> OpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            throw new InvalidOperationException(
                $"Oracle connection string is not configured. Set Databases:{_storeName}:ConnectionString in appsettings or user secrets.");
        }

        var oracleConnection = new OracleConnection(_connectionString);
        var connection = new LoggingDbConnection(
            oracleConnection,
            _loggerFactory.CreateLogger(typeof(LoggingDbConnection).FullName!),
            command =>
            {
                if (command is OracleCommand oracleCommand)
                {
                    oracleCommand.BindByName = true;
                }
            });

        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
