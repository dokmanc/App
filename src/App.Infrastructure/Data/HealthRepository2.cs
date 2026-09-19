using System.Data;
using System.Data.Common;
using System.Globalization;
using RazorApp.Application.Abstractions;
using RazorApp.Domain;

namespace RazorApp.Infrastructure.Data;

public sealed class HealthRepository2 : IHealthRepository
{
    private const string ProbeSql = "SELECT :probe FROM dual";

    private readonly IDbConnectionFactory _connectionFactory;

    public HealthRepository2(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<DatabaseHealth> CheckAsync(CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory.OpenConnectionAsync(cancellationToken);
        using var command = connection.CreateCommand();
        command.CommandText = ProbeSql;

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
            ? "Oracle responded to SELECT :probe FROM dual (ADO.NET)."
            : $"Unexpected result from dual: {result}.";

        return new DatabaseHealth(reachable, DateTimeOffset.UtcNow, message);
    }
}
