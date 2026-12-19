using System.Data.Common;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;

namespace App.Infrastructure.Data;

/// <summary>
/// Creates and opens Oracle connections for a named store while applying application command-logging wrappers.
/// </summary>
public sealed class OracleConnectionFactory : IDbConnectionFactory
{
    private readonly string storeName;

    private readonly string? connectionString;

    private readonly ILoggerFactory loggerFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="OracleConnectionFactory"/> class.
    /// </summary>
    /// <param name="storeName">The store name supplied to the operation.</param>
    /// <param name="connectionString">The connection string supplied to the operation.</param>
    /// <param name="loggerFactory">The logger factory supplied to the operation.</param>
    public OracleConnectionFactory(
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
    public string Provider => DatabaseProviders.Oracle;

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
                $"Oracle connection string is not configured. Set Databases:{this.storeName}:ConnectionString in appsettings or user secrets.");
        }

        OracleConnection oracleConnection = new(this.connectionString);

        LoggingDbConnection loggingDbConnection = new(
            dbConnection: oracleConnection,
            storeName: this.storeName,
            logger: this.loggerFactory.CreateLogger(typeof(LoggingDbConnection).FullName!),
            configureCommand: command =>
            {
                if (command is OracleCommand oracleCommand)
                {
                    oracleCommand.BindByName = true;
                }
            });

        await loggingDbConnection.OpenAsync(cancellationToken);
        return loggingDbConnection;
    }
}
