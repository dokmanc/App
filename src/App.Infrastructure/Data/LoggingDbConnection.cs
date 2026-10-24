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
    public LoggingDbConnection(
        DbConnection inner,
        ILogger logger,
        Action<DbCommand>? configureCommand = null)
    {
        this.dbConnection = inner;
        this.logger = logger;
        this.configureCommand = configureCommand;
    }

    /// <summary>
    /// Gets the inner.
    /// </summary>
    internal DbConnection Inner => this.dbConnection;

    [AllowNull]
    public override string ConnectionString
    {
        get => this.dbConnection.ConnectionString ?? string.Empty;
        set => this.dbConnection.ConnectionString = value;
    }

    /// <summary>
    /// Gets the database.
    /// </summary>
    public override string Database => this.dbConnection.Database;

    /// <summary>
    /// Gets the data source.
    /// </summary>
    public override string DataSource => this.dbConnection.DataSource;

    /// <summary>
    /// Gets the server version.
    /// </summary>
    public override string ServerVersion => this.dbConnection.ServerVersion;

    /// <summary>
    /// Gets the state.
    /// </summary>
    public override ConnectionState State => this.dbConnection.State;

    /// <summary>
    /// Executes changedatabase.
    /// </summary>
    /// <param name="database name">The database name value.</param>
    public override void ChangeDatabase(string databaseName) => this.dbConnection.ChangeDatabase(databaseName);

    /// <summary>
    /// Executes close.
    /// </summary>
    public override void Close() => this.dbConnection.Close();

    /// <summary>
    /// Executes open.
    /// </summary>
    public override void Open() => this.dbConnection.Open();

    /// <summary>
    /// Executes openasync asynchronously.
    /// </summary>
    /// <param name="cancellation token">The cancellation token value.</param>
    /// <returns>A task that completes when the operation finishes.</returns>
    public override Task OpenAsync(CancellationToken cancellationToken) => this.dbConnection.OpenAsync(cancellationToken);

    /// <summary>
    /// Executes closeasync asynchronously.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    public override Task CloseAsync() => this.dbConnection.CloseAsync();

    /// <summary>
    /// Executes begindbtransaction.
    /// </summary>
    /// <param name="isolationLevel">The isolationlevel value.</param>
    /// <returns>The computed result.</returns>
    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
        this.dbConnection.BeginTransaction(isolationLevel);

    /// <summary>
    /// Creates db command.
    /// </summary>
    /// <returns>The operation result.</returns>
    protected override DbCommand CreateDbCommand()
    {
        DbCommand command = this.dbConnection.CreateCommand();
        this.configureCommand?.Invoke(command);
        return new LoggingDbCommand(command, this, this.logger);
    }

    /// <summary>
    /// Executes dispose.
    /// </summary>
    /// <param name="disposing">The disposing value.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            this.dbConnection.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Executes dispose async.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    public override async ValueTask DisposeAsync()
    {
        await this.dbConnection.DisposeAsync();
        await base.DisposeAsync();
    }
}
