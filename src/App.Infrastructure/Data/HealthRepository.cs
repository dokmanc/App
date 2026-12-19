using System.Data;
using System.Data.Common;
using System.Globalization;
using App.Application.Abstractions;
using App.Domain;
using Microsoft.Extensions.Logging;

namespace App.Infrastructure.Data;

/// <summary>
/// Performs health probe SQL against each configured data store and maps results into domain health records.
/// </summary>
public sealed class HealthRepository : IHealthRepository
{
    private readonly IReadOnlyList<IDbConnectionFactory> factories;
    private readonly ISqlScriptReader sqlScriptReader;

    /// <summary>
    /// Initializes a new instance of the <see cref="HealthRepository"/> class.
    /// </summary>
    /// <param name="factories">The factories supplied to the operation.</param>
    /// <param name="sqlScriptReader">The sql script reader supplied to the operation.</param>
    /// <param name="logger">The logger supplied to the operation.</param>
    public HealthRepository(
        IReadOnlyList<IDbConnectionFactory> factories,
        ISqlScriptReader sqlScriptReader,
        ILogger<HealthRepository> logger)
    {
        this.factories = factories;
        this.sqlScriptReader = sqlScriptReader;
    }

    /// <summary>
    /// Runs health probes against all configured database connections.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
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
            string probeSql = this.sqlScriptReader.Read(factory.StoreName, SqlScripts.HealthProbe);
            await using DbConnection connection = await factory.OpenConnectionAsync(cancellationToken);

            await using DbCommand command = connection.CreateCommand();
            command.CommandText = probeSql;

            DbParameter probe = command.CreateParameter();
            probe.ParameterName = "probe";
            probe.DbType = DbType.Int32;
            probe.Value = 1;
            command.Parameters.Add(probe);

            object? value = await command.ExecuteScalarAsync(
                "Health probe",
                cancellationToken,
                redact: ["probe"]);

            int result = Convert.ToInt32(value, CultureInfo.InvariantCulture);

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