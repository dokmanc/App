using App.Application.Abstractions;
using App.Domain;
using Dapper;

namespace App.Infrastructure.Data;

public sealed class HealthRepository : IHealthRepository
{
    private readonly IReadOnlyList<IDbConnectionFactory> factories;
    private readonly ISqlScriptReader sql;

    public HealthRepository(
        IReadOnlyList<IDbConnectionFactory> factories,
        ISqlScriptReader sql)
    {
        this.factories = factories;
        this.sql = sql;
    }

    public async Task<IReadOnlyList<DatabaseHealth>> CheckAllAsync(CancellationToken cancellationToken = default)
    {
        Task<DatabaseHealth>[] checks = this.factories
            .Select(factory => CheckOneAsync(factory, cancellationToken))
            .ToArray();

        return await Task.WhenAll(checks);
    }

    private async Task<DatabaseHealth> CheckOneAsync(
        IDbConnectionFactory factory,
        CancellationToken cancellationToken)
    {
        DateTimeOffset checkedAt = DateTimeOffset.UtcNow;

        try
        {
            string probeSql = this.sql.Read(factory.StoreName, SqlScripts.HealthProbe);
            using System.Data.IDbConnection connection = await factory.OpenConnectionAsync(cancellationToken);

            int result = await connection.ExecuteScalarAsync<int>(
                new CommandDefinition(probeSql, new { probe = 1 }, cancellationToken: cancellationToken));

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
