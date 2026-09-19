using System.Data;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;

namespace App.Infrastructure.Data;

public sealed class OracleConnectionFactory : IDbConnectionFactory
{
    private readonly string storeName;
    private readonly string? connectionString;
    private readonly ILoggerFactory loggerFactory;

    public OracleConnectionFactory(
        string storeName,
        string? connectionString,
        ILoggerFactory loggerFactory)
    {
        this.storeName = storeName;
        this.connectionString = connectionString;
        this.loggerFactory = loggerFactory;
    }

    public string StoreName => this.storeName;

    public string Provider => DatabaseProviders.Oracle;

    public async Task<IDbConnection> OpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(this.connectionString))
        {
            throw new InvalidOperationException(
                $"Oracle connection string is not configured. Set Databases:{this.storeName}:ConnectionString in appsettings or user secrets.");
        }

        var oracleConnection = new OracleConnection(this.connectionString);
        var connection = new LoggingDbConnection(
            oracleConnection,
            this.loggerFactory.CreateLogger(typeof(LoggingDbConnection).FullName!),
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
