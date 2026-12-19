using System.Data;
using System.Data.Common;
using System.Globalization;
using App.Application.Abstractions;
using App.Application.Rates;
using App.Domain;
using Microsoft.Extensions.DependencyInjection;
using Oracle.ManagedDataAccess.Client;

namespace App.Infrastructure.Data;

/// <summary>
/// Persists and queries rate data using SQL scripts, including concurrency-aware update and delete behavior.
/// </summary>
public sealed class RateRepository : IRateRepository
{
    // ORA-00001, raised by the primary key on (RATE_NAME, EFF_DT).
    private const int UniqueConstraintViolated = 1;

    private const string GetCallRatesProcedure = "C39293.Rates.GetCallRates";

    private readonly IDbConnectionFactory connectionFactory;

    private readonly ISqlScriptReader sqlScriptReader;

    /// <summary>
    /// Initializes a new instance of the <see cref="RateRepository"/> class.
    /// </summary>
    /// <param name="connectionFactory">The connection factory supplied to the operation.</param>
    /// <param name="sqlScriptReader">The sql script reader supplied to the operation.</param>
    public RateRepository(
        [FromKeyedServices(DatabaseStores.Fds)] IDbConnectionFactory connectionFactory,
        ISqlScriptReader sqlScriptReader) // {NOTE} unfiled/mdU7c618iDv1uSYJCHTXon.md {EDIT} {DELETE}
    {
        this.connectionFactory = connectionFactory;
        this.sqlScriptReader = sqlScriptReader;
    }

    /// <summary>
    /// Lists rate snapshots for the configured store and optional filter.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="nameFilter">The name filter supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task<IReadOnlyList<Rate>> ListAsync(
        string? nameFilter,
        CancellationToken cancellationToken = default)
    {
        // string sql = GetFdsScript(SqlScripts.RateList);
        await using DbConnection connection = await this.connectionFactory.OpenConnectionAsync(cancellationToken);
        await using DbCommand command = connection.CreateCommand();

        // command.CommandText = sql;
        // command.AddParameter("nameFilter", nameFilter, DbType.String);
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = GetCallRatesProcedure;

        // command.AddParameter("RateFilter", nameFilter, DbType.String);
        command.Parameters.Add(new OracleParameter("RateFilter", OracleDbType.Varchar2, nameFilter ?? (object)DBNull.Value, ParameterDirection.Input));
        command.Parameters.Add(new OracleParameter("RatesCursor", OracleDbType.RefCursor, DBNull.Value, ParameterDirection.Output));

        await using DbDataReader reader = await command.ExecuteReaderAsync(
            "Query to get a list of Rates",
            cancellationToken);

        List<RateRow> rateRows = [];

        while (await reader.ReadAsync(cancellationToken))
        {
            rateRows.Add(ReadRateRow(reader));
        }

        return [.. rateRows.Select(rateRow => rateRow.ToRate())];
    }

    /// <summary>
    /// Finds a <see cref="RateSnapshot"/> by <see cref="RateKey"/>.
    /// </summary>
    /// <param name="key">The key to find.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The rate snapshot if found, otherwise null.</returns>
    public async Task<RateSnapshot?> FindAsync(
        RateKey key,
        CancellationToken cancellationToken = default)
    {
        string sql = GetFdsScript(SqlScripts.RateFind);

        await using DbConnection connection = await this.connectionFactory.OpenConnectionAsync(cancellationToken);
        await using DbCommand command = connection.CreateCommand();
        command.CommandText = sql;
        AddKeyParameters(command, key);

        await using DbDataReader reader = await command.ExecuteReaderAsync(
            "Querying Rates by Key",
            cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return ReadRateRow(reader).ToSnapshot();
    }

    /// <summary>
    /// Counts rows matching the specified rate key.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="key">Key identifying the target item.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task<int> CountAsync(RateKey key, CancellationToken cancellationToken = default)
    {
        string sql = GetFdsScript(SqlScripts.RateCount);

        await using DbConnection connection = await this.connectionFactory.OpenConnectionAsync(cancellationToken);
        await using DbCommand command = connection.CreateCommand();
        command.CommandText = sql;
        AddKeyParameters(command, key);

        object? value = await command.ExecuteScalarAsync(
            "Executing query to get Rate Count",
            cancellationToken);

        return Convert.ToInt32(value, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Inserts a new rate row and returns affected-row count.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="rate">Rate to process.</param>
    /// <param name="version">The version supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task<int> InsertAsync(
        Rate rate,
        RateVersion version,
        CancellationToken cancellationToken = default)
    {
        string sql = GetFdsScript(SqlScripts.RateInsert);

        await using DbConnection connection = await this.connectionFactory.OpenConnectionAsync(cancellationToken);

        try
        {
            await using DbCommand command = connection.CreateCommand();
            command.CommandText = sql;
            AddRateParameters(command, rate);
            command.Parameters.Add(new OracleParameter("updatedAt", OracleDbType.TimeStamp, version.ToTimestamp(), ParameterDirection.Input));

            return await command.ExecuteNonQueryAsync(
                "Execute SQL to Insert a Rate",
                cancellationToken);
        }
        catch (OracleException ex) when (ex.Number == UniqueConstraintViolated)
        {
            throw new DuplicateRateException(rate.Key, ex);
        }
    }

    /// <summary>
    /// Updates a rate using optimistic-concurrency checks and validation rules.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="originalKey">The original key supplied to the operation.</param>
    /// <param name="rate">Rate to process.</param>
    /// <param name="expected">The expected supplied to the operation.</param>
    /// <param name="next">The next supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task<int> UpdateAsync(
        RateKey originalKey,
        Rate rate,
        RateVersion expected,
        RateVersion next,
        CancellationToken cancellationToken = default)
    {
        // UPD_TS in the predicate is the concurrency check: the row is written
        // only while it still holds the version the form was loaded with.
        string sql = GetFdsScript(SqlScripts.RateUpdate);

        await using DbConnection connection = await this.connectionFactory.OpenConnectionAsync(cancellationToken);

        try
        {
            await using DbCommand command = connection.CreateCommand();
            command.CommandText = sql;
            AddRateParameters(command, rate);
            command.Parameters.Add(new OracleParameter("updatedAt", OracleDbType.TimeStamp, next.ToTimestamp(), ParameterDirection.Input));
            command.Parameters.Add(new OracleParameter("originalName", OracleDbType.Varchar2, originalKey.Name, ParameterDirection.Input));
            command.Parameters.Add(new OracleParameter("originalEffectiveDate", OracleDbType.Date, ToDateTime(originalKey.EffectiveDate), ParameterDirection.Input));
            command.Parameters.Add(new OracleParameter("expectedUpdatedAt", OracleDbType.TimeStamp, expected.ToTimestamp(), ParameterDirection.Input));

            return await command.ExecuteNonQueryAsync(
                "Execute SQL to Update a Rate",
                cancellationToken);
        }
        catch (OracleException ex) when (ex.Number == UniqueConstraintViolated)
        {
            throw new DuplicateRateException(rate.Key, ex);
        }
    }

    /// <summary>
    /// Deletes a rate using optimistic-concurrency checks.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="key">Key identifying the target item.</param>
    /// <param name="expected">The expected supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task<int> DeleteAsync(
        RateKey key,
        RateVersion expected,
        CancellationToken cancellationToken = default)
    {
        // Same concurrency check as the update: the row goes only while it
        // still holds the version the confirmation was built from.
        string sql = GetFdsScript(SqlScripts.RateDelete);

        await using DbConnection connection = await this.connectionFactory.OpenConnectionAsync(cancellationToken);
        await using DbCommand command = connection.CreateCommand();
        command.CommandText = sql;
        AddKeyParameters(command, key);
        command.Parameters.Add(new OracleParameter("expectedUpdatedAt", OracleDbType.TimeStamp, expected.ToTimestamp(), ParameterDirection.Input));

        return await command.ExecuteNonQueryAsync(
            "Execute SQL to Delete a Rate",
            cancellationToken);
    }

    // OracleDbType.Date keeps the date columns bound as Oracle DATE. Left to infer,
    // a DateTime binds as TIMESTAMP, which makes Oracle convert the column and
    // gives up the index the midnight constraint earned.

    /// <summary>
    /// Adds the name and effective date of a rate key.
    /// </summary>
    private static void AddKeyParameters(DbCommand command, RateKey key)
    {
        command.Parameters.Add(new OracleParameter("name", OracleDbType.Varchar2, key.Name, ParameterDirection.Input));
        command.Parameters.Add(new OracleParameter("effectiveDate", OracleDbType.Date, ToDateTime(key.EffectiveDate), ParameterDirection.Input));
    }

    /// <summary>
    /// Adds the columns written by an insert or update.
    /// </summary>
    private static void AddRateParameters(DbCommand command, Rate rate)
    {
        command.Parameters.Add(new OracleParameter("name", OracleDbType.Varchar2, rate.Name, ParameterDirection.Input));
        command.Parameters.Add(new OracleParameter("amount", OracleDbType.Decimal, rate.Amount, ParameterDirection.Input));
        command.Parameters.Add(new OracleParameter("effectiveDate", OracleDbType.Date, ToDateTime(rate.EffectiveDate), ParameterDirection.Input));
        command.Parameters.Add(new OracleParameter("cancelDate", OracleDbType.Date, ToDateTime(rate.CancelDate), ParameterDirection.Input));
    }

    /// <summary>
    /// Maps one result row onto the RateRow query shape.
    /// </summary>
    private static RateRow ReadRateRow(DbDataReader reader) =>
        new()
        {
            Name = reader.GetString("Name"),
            Amount = reader.Get<decimal>("Amount")!.Value,
            EffectiveDate = reader.Get<DateTime>("EffectiveDate"),
            CancelDate = reader.Get<DateTime>("CancelDate"),
            UpdatedAt = reader.Get<DateTime>("UpdatedAt"),
        };

    /// <summary>
    /// Converts a date to a date and time at midnight.
    /// </summary>
    /// <param name="date">The date to convert.</param>
    /// <returns>The date at midnight.</returns>
    private static DateTime ToDateTime(DateOnly date) => date.ToDateTime(TimeOnly.MinValue);

    /// <summary>
    /// Resolves SQL script text for the current store. Assumes the current store is FDS.
    /// </summary>
    /// <param name="name">Name of the item.</param>
    /// <returns>The value produced by this evaluation.</returns>
    private string GetFdsScript(string name) => this.sqlScriptReader.Read(DatabaseStores.Fds, name);
}
