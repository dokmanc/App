using System.Data;
using Dapper;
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
    private readonly ISqlScriptReader sql;

    /// <summary>
    /// Initializes a new instance of the <see cref="RateRepository"/> class.
    /// </summary>
    public RateRepository(
        [FromKeyedServices(DatabaseStores.Fds)] IDbConnectionFactory connectionFactory,
        ISqlScriptReader sql) // {NOTE} unfiled/mdU7c618iDv1uSYJCHTXon.md {EDIT} {DELETE}
    {
        this.connectionFactory = connectionFactory;
        this.sql = sql;
    }

    /// <summary>
    /// Resolves SQL script text for the current store.
    /// </summary>
    /// <param name="name">The name parameter.</param>
    /// <returns>The value produced by this evaluation.</returns>
    private string Script(string name) => this.sql.Read(DatabaseStores.Fds, name);

    /// <summary>
    /// Lists rate snapshots for the configured store and optional filter.
    /// </summary>
    public async Task<RatePage> ListAsync(
        string? nameFilter,
        CancellationToken cancellationToken = default)
    {
        string sql = Script(SqlScripts.RateList);

        using IDbConnection connection = await this.connectionFactory.OpenConnectionAsync(cancellationToken);

        IEnumerable<RateRow> rows = await connection.QueryAsync<RateRow>(
            new CommandDefinition(sql, new { nameFilter }, cancellationToken: cancellationToken), "Query to get a list of Rates");

        List<Rate> rates = new();
        int unkeyed = 0;

        foreach (RateRow row in rows)
        {
            Rate? rate = row.ToRate();

            if (rate is null)
            {
                unkeyed++;
                continue;
            }

            rates.Add(rate);
        }

        return new RatePage(rates, unkeyed);
    }

    /// <summary>
    /// Finds a rate snapshot by key.
    /// </summary>
    public async Task<RateSnapshot?> FindAsync(
        RateKey key,
        CancellationToken cancellationToken = default)
    {
        string sql = Script(SqlScripts.RateFind);

        using IDbConnection connection = await this.connectionFactory.OpenConnectionAsync(cancellationToken);

        RateRow? row = await connection.QueryFirstOrDefaultAsync<RateRow>(
            new CommandDefinition(sql, KeyParameters(key), cancellationToken: cancellationToken), "Querying Rates");

        return row?.ToSnapshot();
    }

    /// <summary>
    /// Counts rows matching the specified rate key.
    /// </summary>
    public async Task<int> CountAsync(RateKey key, CancellationToken cancellationToken = default)
    {
        string sql = Script(SqlScripts.RateCount);

        using IDbConnection connection = await this.connectionFactory.OpenConnectionAsync(cancellationToken);

        return await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(sql, KeyParameters(key), cancellationToken: cancellationToken), "Executing query to get Rate Count");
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

        DynamicParameters parameters = RateParameters(rate);
        parameters.Add("updatedAt", version.ToTimestamp(), DbType.DateTime);

        using IDbConnection connection = await this.connectionFactory.OpenConnectionAsync(cancellationToken);

        try
        {
            return await connection.ExecuteAsync(
                new CommandDefinition(sql, parameters, cancellationToken: cancellationToken), "Execute SQL to Insert a Rate");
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

        DynamicParameters parameters = RateParameters(rate);
        parameters.Add("updatedAt", next.ToTimestamp(), DbType.DateTime);
        parameters.Add("originalName", originalKey.Name, DbType.String);
        parameters.Add("originalEffectiveDate", ToDateTime(originalKey.EffectiveDate), DbType.Date);
        parameters.Add("expectedUpdatedAt", expected.ToTimestamp(), DbType.DateTime);

        using IDbConnection connection = await this.connectionFactory.OpenConnectionAsync(cancellationToken);

        try
        {
            return await connection.ExecuteAsync(
                new CommandDefinition(sql, parameters, cancellationToken: cancellationToken), "Execute SQL to Update a Rate");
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

        DynamicParameters parameters = KeyParameters(key);
        parameters.Add("expectedUpdatedAt", expected.ToTimestamp(), DbType.DateTime);

        using IDbConnection connection = await this.connectionFactory.OpenConnectionAsync(cancellationToken);

        return await connection.ExecuteAsync(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken), "Execute SQL to Delete a Rate");
    }

    // DbType.Date keeps the date columns bound as Oracle DATE. Left to infer,
    // a DateTime binds as TIMESTAMP, which makes Oracle convert the column and
    // gives up the index the midnight constraint earned.
    /// <summary>
    /// Builds Dapper parameters for a rate key lookup.
    /// </summary>
    /// <param name="key">Domain key identifying the target record.</param>
    /// <returns>The value produced by the operation.</returns>
    private static DynamicParameters KeyParameters(RateKey key)
    {
        DynamicParameters parameters = new();
        parameters.Add("name", key.Name, DbType.String);
        parameters.Add("effectiveDate", ToDateTime(key.EffectiveDate), DbType.Date);
        return parameters;
    }

    /// <summary>
    /// Builds Dapper parameters for inserting or updating a rate.
    /// </summary>
    /// <param name="rate">Rate entity being validated or persisted.</param>
    /// <returns>The value produced by the operation.</returns>
    private static DynamicParameters RateParameters(Rate rate)
    {
        DynamicParameters parameters = new();
        parameters.Add("name", rate.Name, DbType.String);
        parameters.Add("amount", rate.Amount, DbType.Decimal);
        parameters.Add("effectiveDate", ToDateTime(rate.EffectiveDate), DbType.Date);
        parameters.Add("cancelDate", ToDateTime(rate.CancelDate), DbType.Date);
        return parameters;
    }

    /// <summary>
    /// Converts the current value into datetime.
    /// </summary>
    /// <param name="date">The date parameter.</param>
    /// <returns>The value produced by this evaluation.</returns>
    private static DateTime ToDateTime(DateOnly date) => date.ToDateTime(TimeOnly.MinValue);

    /// <summary>
    /// Represents the nullable shape returned by SQL queries before conversion to domain rate snapshots.
    /// </summary>
    private sealed class RateRow
    {
        /// <summary>
        /// Gets or sets the name used by this component.
        /// </summary>
        public string? Name { get; init; }

        /// <summary>
        /// Gets or sets the amount used by this component.
        /// </summary>
        public decimal? Amount { get; init; }

        /// <summary>
        /// Gets or sets the effective date used by this component.
        /// </summary>
        public DateTime? EffectiveDate { get; init; }

        /// <summary>
        /// Gets or sets the cancel date used by this component.
        /// </summary>
        public DateTime? CancelDate { get; init; }

        /// <summary>
        /// Gets or sets the updated at used by this component.
        /// </summary>
        public DateTime? UpdatedAt { get; init; }

        /// <summary>
        /// Returns null when the row cannot be identified, which happens when
        /// the nullable RATE_NAME or EFF_DT columns are empty.
        /// </summary>
        public Rate? ToRate()
        {
            if (string.IsNullOrWhiteSpace(Name) || EffectiveDate is null)
            {
                return null;
            }

            return new Rate(
                Name,
                Amount ?? 0m,
                DateOnly.FromDateTime(EffectiveDate.Value),
                CancelDate is null
                    ? RateRules.NeverCancels
                    : DateOnly.FromDateTime(CancelDate.Value));
        }

        /// <summary>
        /// Converts the current value into snapshot.
        /// </summary>
        /// <returns>The value produced by this evaluation.</returns>
        public RateSnapshot? ToSnapshot() =>
            ToRate() is { } rate
                ? new RateSnapshot(rate, RateVersion.FromTimestamp(UpdatedAt))
                : null;
    }
}
