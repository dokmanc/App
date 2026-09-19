using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;

namespace RazorApp.Infrastructure.Data;

internal sealed class LoggingDbConnection : DbConnection
{
    private readonly DbConnection dbConnection;
    private readonly ILogger logger;

    public LoggingDbConnection(DbConnection inner, ILogger logger)
    {
        dbConnection = inner;
        this.logger = logger;
    }

    internal DbConnection Inner => dbConnection;

    [AllowNull]
    public override string ConnectionString
    {
        get => dbConnection.ConnectionString ?? string.Empty;
        set => dbConnection.ConnectionString = value;
    }

    public override string Database => dbConnection.Database;

    public override string DataSource => dbConnection.DataSource;

    public override string ServerVersion => dbConnection.ServerVersion;

    public override ConnectionState State => dbConnection.State;

    public override void ChangeDatabase(string databaseName) => dbConnection.ChangeDatabase(databaseName);

    public override void Close() => dbConnection.Close();

    public override void Open() => dbConnection.Open();

    public override Task OpenAsync(CancellationToken cancellationToken) => dbConnection.OpenAsync(cancellationToken);

    public override Task CloseAsync() => dbConnection.CloseAsync();

    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
        dbConnection.BeginTransaction(isolationLevel);

    protected override DbCommand CreateDbCommand()
    {
        var command = dbConnection.CreateCommand();

        if (command is OracleCommand oracleCommand)
        {
            oracleCommand.BindByName = true;
        }

        return new LoggingDbCommand(command, this, logger);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            dbConnection.Dispose();
        }

        base.Dispose(disposing);
    }

    public override async ValueTask DisposeAsync()
    {
        await dbConnection.DisposeAsync();
        await base.DisposeAsync();
    }
}
