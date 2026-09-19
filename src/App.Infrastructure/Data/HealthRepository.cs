using Dapper;
using App.Application.Abstractions;
using App.Domain;

namespace App.Infrastructure.Data;

public sealed class HealthRepository : IHealthRepository
{
    private readonly IReadOnlyList<IDbConnectionFactory> _factories;

    public HealthRepository(IEnumerable<IDbConnectionFactory> factories)
    {
        _factories = factories.ToList();
    }

    public async Task<IReadOnlyList<DatabaseHealth>> CheckAllAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<DatabaseHealth>(_factories.Count);
        foreach (var factory in _factories)
        {
            results.Add(await CheckOneAsync(factory, cancellationToken));
        }

        return results;
    }

    private static async Task<DatabaseHealth> CheckOneAsync(
        IDbConnectionFactory factory,
        CancellationToken cancellationToken)
    {
        var checkedAt = DateTimeOffset.UtcNow;

        try
        {
            using var connection = await factory.OpenConnectionAsync(cancellationToken);

            var result = await connection.ExecuteScalarAsync<int>(
                new CommandDefinition(factory.HealthProbeSql, new { probe = 1 }, cancellationToken: cancellationToken));

            var reachable = result == 1;
            var message = reachable
                ? $"Database responded to {factory.HealthProbeSql}."
                : $"Unexpected health probe result: {result}.";

            return new DatabaseHealth(factory.StoreName, factory.Provider, reachable, checkedAt, message);
        }
        catch (Exception ex)
        {
            return new DatabaseHealth(factory.StoreName, factory.Provider, false, checkedAt, ex.Message);
        }
    }
}
