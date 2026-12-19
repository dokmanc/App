using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace App.Infrastructure.Data;

/// <summary>
/// Decorates an open database connection so created commands are automatically wrapped with logging behavior.
/// </summary>
internal sealed class LoggingDbConnection : DbConnection
{
    private readonly DbConnection dbConnection;

    private readonly ILogger logger;

    private readonly Action<DbCommand>? configureCommand;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoggingDbConnection"/> class.
    /// </summary>
    /// <param name="dbConnection">The db connection supplied to the operation.</param>
    /// <param name="storeName">The store name supplied to the operation.</param>
    /// <param name="logger">The logger supplied to the operation.</param>
    /// <param name="configureCommand">The configure command supplied to the operation.</param>
    public LoggingDbConnection(
        DbConnection dbConnection,
        string storeName,
        ILogger logger,
        Action<DbCommand>? configureCommand = null)
    {
        this.dbConnection = dbConnection;
        this.StoreName = storeName;
        this.logger = logger;
        this.configureCommand = configureCommand;
    }

    /// <summary>
    /// Gets or sets the connection string.
    /// </summary>
    [AllowNull]
    public override string ConnectionString
    {
        get => this.dbConnection.ConnectionString ?? string.Empty;
        set => this.dbConnection.ConnectionString = value;
    }

    /// <summary>
    /// Gets the database used by this component.
    /// </summary>
    public override string Database => this.dbConnection.Database;

    /// <summary>
    /// Gets the data source used by this component.
    /// </summary>
    public override string DataSource => this.dbConnection.DataSource;

    /// <summary>
    /// Gets the server version used by this component.
    /// </summary>
    public override string ServerVersion => this.dbConnection.ServerVersion;

    /// <summary>
    /// Gets the state used by this component.
    /// </summary>
    public override ConnectionState State => this.dbConnection.State;

    /// <summary>
    /// Gets the database key from the Databases section, such as Fds or Safer.
    /// </summary>
    internal string StoreName { get; }

    /// <summary>
    /// Gets the inner DbConnection used by this component.
    /// </summary>
    internal DbConnection DbConnection => this.dbConnection;

    /// <summary>
    /// Changes the current database on the underlying connection.
    /// </summary>
    /// <param name="databaseName">The database name supplied to the operation.</param>
    public override void ChangeDatabase(string databaseName) => this.dbConnection.ChangeDatabase(databaseName);

    /// <summary>
    /// Clears shared sink-failure state during shutdown.
    /// </summary>
    public override void Close() => this.dbConnection.Close();

    /// <summary>
    /// Opens the underlying database connection.
    /// </summary>
    public override void Open() => this.dbConnection.Open();

    /// <summary>
    /// Opens the underlying database connection asynchronously.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task that completes when the operation finishes.</returns>
    public override Task OpenAsync(CancellationToken cancellationToken) => this.dbConnection.OpenAsync(cancellationToken);

    /// <summary>
    /// Closes the underlying database connection asynchronously.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    public override Task CloseAsync() => this.dbConnection.CloseAsync();

    /// <summary>
    /// Asynchronously disposes the wrapped connection and then disposes the base wrapper state.
    /// </summary>
    /// <returns>A task that completes when both disposal steps finish.</returns>
    public override async ValueTask DisposeAsync()
    {
        await this.dbConnection.DisposeAsync();
        await base.DisposeAsync();
    }

    /// <summary>
    /// Begins a transaction on the underlying connection.
    /// </summary>
    /// <param name="isolationLevel">The isolation level supplied to the operation.</param>
    /// <returns>The value produced by this evaluation.</returns>
    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
        this.dbConnection.BeginTransaction(isolationLevel);

    /// <summary>
    /// Creates a command for the underlying connection.
    /// </summary>
    /// <returns>The value produced by the operation.</returns>
    protected override DbCommand CreateDbCommand()
    {
        DbCommand command = this.dbConnection.CreateCommand();
        this.configureCommand?.Invoke(command);
        return new LoggingDbCommand(command, this, this.logger);
    }

    /// <summary>
    /// Disposes the wrapped resource and releases associated logging state.
    /// </summary>
    /// <param name="disposing">The disposing supplied to the operation.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            this.dbConnection.Dispose();
        }

        base.Dispose(disposing);
    }
}
