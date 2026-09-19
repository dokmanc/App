using Dapper;
using RazorApp.Application.Abstractions;
using RazorApp.Domain;

namespace RazorApp.Infrastructure.Data;

public sealed class HealthRepository : IHealthRepository
{
    private const string ProbeSql = "SELECT :probe \r\n FROM dual";

    private readonly IDbConnectionFactory _connectionFactory;

    public HealthRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<DatabaseHealth> CheckAsync(CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory.OpenConnectionAsync(cancellationToken);
        
        var result = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(ProbeSql, new { probe = 1 }, cancellationToken: cancellationToken));

        var reachable = result == 1;
        var message = reachable
            ? "Oracle responded to SELECT :probe FROM dual."
            : $"Unexpected result from dual: {result}.";

        return new DatabaseHealth(reachable, DateTimeOffset.UtcNow, message);
    }
}
