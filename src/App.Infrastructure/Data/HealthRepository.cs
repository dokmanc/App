using System.Data.Common;
using App.Application.Abstractions;
using App.Domain;
using Dapper;                               //comment in and out depending on whether we are toggling Dapper or ADO for the health probe.  Dapper is the default, but ADO is kept so it can be restored if needed.
namespace App.Infrastructure.Data;

/// <summary>
/// Performs health probe SQL against each configured data store and maps results into domain health records.
/// </summary>
public sealed class HealthRepository : IHealthRepository
{
    private readonly IReadOnlyList<IDbConnectionFactory> factories;
    private readonly ISqlScriptReader sql;

    /// <summary>
    /// Initializes a new instance of the <see cref="HealthRepository"/> class.
    /// </summary>
    public HealthRepository(
        IReadOnlyList<IDbConnectionFactory> factories,
        ISqlScriptReader sql)
    {
        this.factories = factories;
        this.sql = sql;
    }

    /// <summary>
    /// Runs health probes against all configured database connections.
    /// </summary>
    public async Task<IReadOnlyList<DatabaseHealth>> CheckAllAsync(CancellationToken cancellationToken = default)
    {
        Task<DatabaseHealth>[] checks = this.factories
            .Select(factory => CheckOneAsync(factory, cancellationToken))
            .ToArray();

        return await Task.WhenAll(checks);
    }

    /// <summary>
    /// Runs the health probe for a single database connection.
    /// </summary>
    private async Task<DatabaseHealth> CheckOneAsync(
        IDbConnectionFactory factory,
        CancellationToken cancellationToken)
    {
        DateTimeOffset checkedAt = DateTimeOffset.UtcNow;

        try
        {
            string probeSql = this.sql.Read(factory.StoreName, SqlScripts.HealthProbe);
            using System.Data.IDbConnection connection = await factory.OpenConnectionAsync(cancellationToken);

            // Dapper version, kept so it can be restored:
            int result = await connection.ExecuteScalarAsync<int>(
                new CommandDefinition(probeSql, new { probe = 1 }, cancellationToken: cancellationToken),
                "Health probe");

            //int result = await connection.ExecuteScalarAsync<int>(
            //    probeSql,
            //    "Health probe",
            //    cancellationToken,
            //    command =>
            //    {
            //        DbParameter parameter = command.CreateParameter();
            //        parameter.ParameterName = "probe";
            //        parameter.Value = 1;
            //        command.Parameters.Add(parameter);
            //    },
            //    redact: ["probe"]);

            bool reachable = result == 1;

            string message = reachable
                ? $"Database responded to {probeSql}."
                : $"Unexpected health probe result: {result}.";

            return new DatabaseHealth(factory.StoreName, factory.Provider, reachable, checkedAt, message);
        }
        catch (Exception ex)
        {
            return new DatabaseHealth(factory.StoreName, factory.Provider, false, checkedAt, ex.Message);
        }
    }
}
