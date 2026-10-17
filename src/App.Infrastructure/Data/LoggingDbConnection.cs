using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace App.Infrastructure.Data;

internal sealed class LoggingDbConnection : DbConnection
{
    private readonly DbConnection dbConnection;
    private readonly ILogger logger;
    private readonly Action<DbCommand>? configureCommand;

    public LoggingDbConnection(
        DbConnection inner,
        ILogger logger,
        Action<DbCommand>? configureCommand = null)
    {
        this.dbConnection = inner;
        this.logger = logger;
        this.configureCommand = configureCommand;
    }

    internal DbConnection Inner => this.dbConnection;

    [AllowNull]
    public override string ConnectionString
    {
        get => this.dbConnection.ConnectionString ?? string.Empty;
        set => this.dbConnection.ConnectionString = value;
    }

    public override string Database => this.dbConnection.Database;

    public override string DataSource => this.dbConnection.DataSource;

    public override string ServerVersion => this.dbConnection.ServerVersion;

    public override ConnectionState State => this.dbConnection.State;

    public override void ChangeDatabase(string databaseName) => this.dbConnection.ChangeDatabase(databaseName);

    public override void Close() => this.dbConnection.Close();

    public override void Open() => this.dbConnection.Open();

    public override Task OpenAsync(CancellationToken cancellationToken) => this.dbConnection.OpenAsync(cancellationToken);

    public override Task CloseAsync() => this.dbConnection.CloseAsync();

    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
        this.dbConnection.BeginTransaction(isolationLevel);

    protected override DbCommand CreateDbCommand()
    {
        DbCommand command = this.dbConnection.CreateCommand();
        this.configureCommand?.Invoke(command);
        return new LoggingDbCommand(command, this, this.logger);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            this.dbConnection.Dispose();
        }

        base.Dispose(disposing);
    }

    public override async ValueTask DisposeAsync()
    {
        await this.dbConnection.DisposeAsync();
        await base.DisposeAsync();
    }
}
