using System.Data;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;

namespace RazorApp.Infrastructure.Data;

public sealed class OracleConnectionFactory : IDbConnectionFactory
{
    private readonly string? connectionString;
    private readonly ILoggerFactory loggerFactory;

    public OracleConnectionFactory(IConfiguration configuration, ILoggerFactory loggerFactory)
    {
        this.connectionString = configuration.GetConnectionString("Oracle");
        this.loggerFactory = loggerFactory;
    }

    public async Task<IDbConnection> OpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(this.connectionString))
        {
            throw new InvalidOperationException("Oracle connection string is not configured. Set ConnectionStrings:Oracle in appsettings or user secrets.");
        }

        var oracleConnection = new OracleConnection(this.connectionString);

        LoggingDbConnection? connection = new LoggingDbConnection(
            oracleConnection,
            this.loggerFactory.CreateLogger(typeof(LoggingDbConnection).FullName!));

        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
