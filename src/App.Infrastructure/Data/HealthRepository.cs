using System.Data;
using System.Data.Common;
using System.Globalization;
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
        var results = new List<DatabaseHealth>(this.factories.Count);

        foreach (var factory in this.factories)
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
            var probeSql = this.sql.Read(factory.StoreName, SqlScripts.HealthProbe);
            using var connection = await factory.OpenConnectionAsync(cancellationToken);
            
            // using var command = connection.CreateCommand();
            // command.CommandText = probeSql;

            // var parameter = command.CreateParameter();
            // parameter.ParameterName = "probe";
            // parameter.Value = 1;
            // command.Parameters.Add(parameter);

            // //I added a comment above to change the line number of the next line so I can test to see if the logging works correctly. I want to see if the logging captures the correct line number in the stack trace.
            // //I added another line
            // var scalar = command is DbCommand dbCommand
            //     ? await dbCommand.ExecuteScalarAsync(cancellationToken)
            //     : command.ExecuteScalar();

            // var result = Convert.ToInt32(scalar, CultureInfo.InvariantCulture);

            var result = await connection.ExecuteScalarAsync<int>(
                new CommandDefinition(probeSql, new { probe = 1 }, cancellationToken: cancellationToken));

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
