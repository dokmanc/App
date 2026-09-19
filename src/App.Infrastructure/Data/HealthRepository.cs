using System.Data;
using System.Data.Common;
using System.Globalization;
using App.Application.Abstractions;
using App.Domain;

namespace App.Infrastructure.Data;

public sealed class HealthRepository : IHealthRepository
{
    private readonly IReadOnlyList<IDbConnectionFactory> _factories;
    private readonly ISqlScriptReader _sql;

    public HealthRepository(
        IEnumerable<IDbConnectionFactory> factories,
        ISqlScriptReader sql)
    {
        _factories = factories.ToList();
        _sql = sql;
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

    private async Task<DatabaseHealth> CheckOneAsync(
        IDbConnectionFactory factory,
        CancellationToken cancellationToken)
    {
        var checkedAt = DateTimeOffset.UtcNow;

        try
        {
            var probeSql = _sql.Read(factory.StoreName, SqlScripts.HealthProbe);
            using var connection = await factory.OpenConnectionAsync(cancellationToken);
            using var command = connection.CreateCommand();
            command.CommandText = probeSql;

            var parameter = command.CreateParameter();
            parameter.ParameterName = "probe";
            parameter.Value = 1;
            command.Parameters.Add(parameter);

            var scalar = command is DbCommand dbCommand
                ? await dbCommand.ExecuteScalarAsync(cancellationToken)
                : command.ExecuteScalar();

            var result = Convert.ToInt32(scalar, CultureInfo.InvariantCulture);
            var reachable = result == 1;
            var message = reachable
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
