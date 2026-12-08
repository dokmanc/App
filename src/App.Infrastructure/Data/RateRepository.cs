using System.Data;
using System.Data.Common;
using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Oracle.ManagedDataAccess.Client;
using App.Application.Abstractions;
using App.Application.Rates;
using App.Domain;

namespace App.Infrastructure.Data;

/// <summary>
/// Persists and queries rate data using SQL scripts, including concurrency-aware update and delete behavior.
/// </summary>
public sealed class RateRepository : IRateRepository
{
    // ORA-00001, raised by the primary key on (RATE_NAME, EFF_DT).
    private const int UniqueConstraintViolated = 1;

    private readonly IDbConnectionFactory connectionFactory;
    private readonly ISqlScriptReader sqlScriptReader;

    /// <summary>
    /// Initializes a new instance of the <see cref="RateRepository"/> class.
    /// </summary>
    public RateRepository(
        [FromKeyedServices(DatabaseStores.Fds)] IDbConnectionFactory connectionFactory,
        ISqlScriptReader sqlScriptReader) // {NOTE} unfiled/mdU7c618iDv1uSYJCHTXon.md {EDIT} {DELETE}
    {
        this.connectionFactory = connectionFactory;
        this.sqlScriptReader = sqlScriptReader;
    }

    /// <summary>
    /// Resolves SQL script text for the current store.
    /// </summary>
    /// <param name="name">The name parameter.</param>
    /// <returns>The value produced by this evaluation.</returns>
    private string Script(string name) => this.sqlScriptReader.Read(DatabaseStores.Fds, name);

    /// <summary>
    /// Lists rate snapshots for the configured store and optional filter.
    /// </summary>
    public async Task<IReadOnlyList<Rate>> ListAsync(
        string? nameFilter,
        CancellationToken cancellationToken = default)
    {
        string sql = Script(SqlScripts.RateList);

        await using DbConnection connection = await this.connectionFactory.OpenConnectionAsync(cancellationToken);
        await using DbCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.AddParameter("nameFilter", nameFilter, DbType.String);

        DbDataReader reader;

        using (SqlLog.Describe("Query to get a list of Rates"))
        {
            reader = await command.ExecuteReaderAsync(cancellationToken);
        }

        await using (reader)
        {
            SqlRow row = new(reader);
            List<RateRow> rows = [];

            while (await reader.ReadAsync(cancellationToken))
            {
                rows.Add(ReadRateRow(row));
            }

            return rows.ConvertAll(rateRow => rateRow.ToRate());
        }
    }

    /// <summary>
    /// Finds a rate snapshot by key.
    /// </summary>
    public async Task<RateSnapshot?> FindAsync(
        RateKey key,
        CancellationToken cancellationToken = default)
    {
        string sql = Script(SqlScripts.RateFind);

        await using DbConnection connection = await this.connectionFactory.OpenConnectionAsync(cancellationToken);
        await using DbCommand command = connection.CreateCommand();
        command.CommandText = sql;
        AddKeyParameters(command, key);

        DbDataReader reader;

        using (SqlLog.Describe("Querying Rates"))
        {
            reader = await command.ExecuteReaderAsync(cancellationToken);
        }

        await using (reader)
        {
            SqlRow row = new(reader);

            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ReadRateRow(row).ToSnapshot();
        }
    }

    /// <summary>
    /// Counts rows matching the specified rate key.
    /// </summary>
    public async Task<int> CountAsync(RateKey key, CancellationToken cancellationToken = default)
    {
        string sql = Script(SqlScripts.RateCount);

        await using DbConnection connection = await this.connectionFactory.OpenConnectionAsync(cancellationToken);
        await using DbCommand command = connection.CreateCommand();
        command.CommandText = sql;
        AddKeyParameters(command, key);

        object? value;

        using (SqlLog.Describe("Executing query to get Rate Count"))
        {
            value = await command.ExecuteScalarAsync(cancellationToken);
        }

        return Convert.ToInt32(value, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Inserts a new rate row and returns affected-row count.
    /// </summary>
    public async Task<int> InsertAsync(
        Rate rate,
        RateVersion version,
        CancellationToken cancellationToken = default)
    {
        string sql = Script(SqlScripts.RateInsert);

        await using DbConnection connection = await this.connectionFactory.OpenConnectionAsync(cancellationToken);

        try
        {
            await using DbCommand command = connection.CreateCommand();
            command.CommandText = sql;
            AddRateParameters(command, rate);
            command.AddParameter("updatedAt", version.ToTimestamp(), DbType.DateTime);

            using (SqlLog.Describe("Execute SQL to Insert a Rate"))
            {
                return await command.ExecuteNonQueryAsync(cancellationToken);
            }
        }
        catch (OracleException ex) when (ex.Number == UniqueConstraintViolated)
        {
            throw new DuplicateRateException(rate.Key, ex);
        }
    }

    /// <summary>
    /// Updates a rate using optimistic-concurrency checks and validation rules.
    /// </summary>
    public async Task<int> UpdateAsync(
        RateKey originalKey,
        Rate rate,
        RateVersion expected,
        RateVersion next,
        CancellationToken cancellationToken = default)
    {
        // UPD_TS in the predicate is the concurrency check: the row is written
        // only while it still holds the version the form was loaded with.
        string sql = Script(SqlScripts.RateUpdate);

        await using DbConnection connection = await this.connectionFactory.OpenConnectionAsync(cancellationToken);

        try
        {
            await using DbCommand command = connection.CreateCommand();
            command.CommandText = sql;
            AddRateParameters(command, rate);
            command.AddParameter("updatedAt", next.ToTimestamp(), DbType.DateTime);
            command.AddParameter("originalName", originalKey.Name, DbType.String);
            command.AddParameter("originalEffectiveDate", ToDateTime(originalKey.EffectiveDate), DbType.Date);
            command.AddParameter("expectedUpdatedAt", expected.ToTimestamp(), DbType.DateTime);

            using (SqlLog.Describe("Execute SQL to Update a Rate"))
            {
                return await command.ExecuteNonQueryAsync(cancellationToken);
            }
        }
        catch (OracleException ex) when (ex.Number == UniqueConstraintViolated)
        {
            throw new DuplicateRateException(rate.Key, ex);
        }
    }

    /// <summary>
    /// Deletes a rate using optimistic-concurrency checks.
    /// </summary>
    public async Task<int> DeleteAsync(
        RateKey key,
        RateVersion expected,
        CancellationToken cancellationToken = default)
    {
        // Same concurrency check as the update: the row goes only while it
        // still holds the version the confirmation was built from.
        string sql = Script(SqlScripts.RateDelete);

        await using DbConnection connection = await this.connectionFactory.OpenConnectionAsync(cancellationToken);
        await using DbCommand command = connection.CreateCommand();
        command.CommandText = sql;
        AddKeyParameters(command, key);
        command.AddParameter("expectedUpdatedAt", expected.ToTimestamp(), DbType.DateTime);

        using (SqlLog.Describe("Execute SQL to Delete a Rate"))
        {
            return await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    // DbType.Date keeps the date columns bound as Oracle DATE. Left to infer,
    // a DateTime binds as TIMESTAMP, which makes Oracle convert the column and
    // gives up the index the midnight constraint earned.
    /// <summary>
    /// Adds the name and effective date of a rate key.
    /// </summary>
    private static void AddKeyParameters(DbCommand command, RateKey key)
    {
        command.AddParameter("name", key.Name, DbType.String);
        command.AddParameter("effectiveDate", ToDateTime(key.EffectiveDate), DbType.Date);
    }

    /// <summary>
    /// Adds the columns written by an insert or update.
    /// </summary>
    private static void AddRateParameters(DbCommand command, Rate rate)
    {
        command.AddParameter("name", rate.Name, DbType.String);
        command.AddParameter("amount", rate.Amount, DbType.Decimal);
        command.AddParameter("effectiveDate", ToDateTime(rate.EffectiveDate), DbType.Date);
        command.AddParameter("cancelDate", ToDateTime(rate.CancelDate), DbType.Date);
    }

    /// <summary>
    /// Maps one result row onto the rate query shape.
    /// </summary>
    private static RateRow ReadRateRow(SqlRow row) =>
        new()
        {
            Name = row.GetString("Name"),
            Amount = row.Get<decimal>("Amount"),
            EffectiveDate = row.Get<DateTime>("EffectiveDate"),
            CancelDate = row.Get<DateTime>("CancelDate"),
            UpdatedAt = row.Get<DateTime>("UpdatedAt")
        };

    /// <summary>
    /// Converts the current value into datetime.
    /// </summary>
    /// <param name="date">The date parameter.</param>
    /// <returns>The value produced by this evaluation.</returns>
    private static DateTime ToDateTime(DateOnly date) => date.ToDateTime(TimeOnly.MinValue);
}
