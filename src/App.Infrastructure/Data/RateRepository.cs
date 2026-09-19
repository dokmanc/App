using System.Data;
using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Oracle.ManagedDataAccess.Client;
using App.Application.Abstractions;
using App.Application.Rates;
using App.Domain;

namespace App.Infrastructure.Data;

public sealed class RateRepository : IRateRepository
{
    private const string Table = "FDS_APPS.RATE";

    // ORA-00001, raised by the primary key on (RATE_NAME, EFF_DT).
    private const int UniqueConstraintViolated = 1;

    // CK_RATE_EFF_DT_MIDNIGHT keeps EFF_DT free of a time component, so the key
    // compares against the column directly and the primary key index is usable.
    private const string KeyPredicate = "RATE_NAME = :name AND EFF_DT = :effectiveDate";

    private const string SelectColumns = """
        SELECT RATE_NAME     AS Name,
               RATE_AMT      AS Amount,
               EFF_DT        AS EffectiveDate,
               CANCEL_DT     AS CancelDate,
               UPD_TS        AS UpdatedAt
        """;

    private readonly IDbConnectionFactory _connectionFactory;

    public RateRepository(
        [FromKeyedServices(DatabaseStores.Fds)] IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<RatePage> ListAsync(
        string? nameFilter,
        CancellationToken cancellationToken = default)
    {
        var sql = $"""
            {SelectColumns}
            FROM {Table}
            WHERE (:nameFilter IS NULL OR UPPER(RATE_NAME) LIKE '%' || UPPER(:nameFilter) || '%')
            ORDER BY RATE_NAME, EFF_DT DESC
            """;

        using var connection = await _connectionFactory.OpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<RateRow>(
            new CommandDefinition(sql, new { nameFilter }, cancellationToken: cancellationToken));

        var rates = new List<Rate>();
        var unkeyed = 0;

        foreach (var row in rows)
        {
            var rate = row.ToRate();
            if (rate is null)
            {
                unkeyed++;
                continue;
            }

            rates.Add(rate);
        }

        return new RatePage(rates, unkeyed);
    }

    public async Task<RateSnapshot?> FindAsync(
        RateKey key,
        CancellationToken cancellationToken = default)
    {
        var sql = $"""
            {SelectColumns}
            FROM {Table}
            WHERE {KeyPredicate}
            """;

        using var connection = await _connectionFactory.OpenConnectionAsync(cancellationToken);

        var row = await connection.QueryFirstOrDefaultAsync<RateRow>(
            new CommandDefinition(sql, KeyParameters(key), cancellationToken: cancellationToken));

        return row?.ToSnapshot();
    }

    public async Task<int> CountAsync(RateKey key, CancellationToken cancellationToken = default)
    {
        var sql = $"SELECT COUNT(*) FROM {Table} WHERE {KeyPredicate}";

        using var connection = await _connectionFactory.OpenConnectionAsync(cancellationToken);

        return await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(sql, KeyParameters(key), cancellationToken: cancellationToken));
    }

    public async Task<int> InsertAsync(
        Rate rate,
        RateVersion version,
        CancellationToken cancellationToken = default)
    {
        var sql = $"""
            INSERT INTO {Table} (RATE_NAME, RATE_AMT, EFF_DT, CANCEL_DT, UPD_TS)
            VALUES (:name, :amount, :effectiveDate, :cancelDate, :updatedAt)
            """;

        var parameters = RateParameters(rate);
        parameters.Add("updatedAt", version.ToTimestamp(), DbType.DateTime);

        using var connection = await _connectionFactory.OpenConnectionAsync(cancellationToken);

        try
        {
            return await connection.ExecuteAsync(
                new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
        }
        catch (OracleException ex) when (ex.Number == UniqueConstraintViolated)
        {
            throw new DuplicateRateException(rate.Key, ex);
        }
    }

    public async Task<int> UpdateAsync(
        RateKey originalKey,
        Rate rate,
        RateVersion expected,
        RateVersion next,
        CancellationToken cancellationToken = default)
    {
        // UPD_TS in the predicate is the concurrency check: the row is written
        // only while it still holds the version the form was loaded with.
        var sql = $"""
            UPDATE {Table}
            SET RATE_NAME = :name,
                RATE_AMT = :amount,
                EFF_DT = :effectiveDate,
                CANCEL_DT = :cancelDate,
                UPD_TS = :updatedAt
            WHERE RATE_NAME = :originalName
              AND EFF_DT = :originalEffectiveDate
              AND UPD_TS = :expectedUpdatedAt
            """;

        var parameters = RateParameters(rate);
        parameters.Add("updatedAt", next.ToTimestamp(), DbType.DateTime);
        parameters.Add("originalName", originalKey.Name, DbType.String);
        parameters.Add("originalEffectiveDate", ToDateTime(originalKey.EffectiveDate), DbType.Date);
        parameters.Add("expectedUpdatedAt", expected.ToTimestamp(), DbType.DateTime);

        using var connection = await _connectionFactory.OpenConnectionAsync(cancellationToken);

        try
        {
            return await connection.ExecuteAsync(
                new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
        }
        catch (OracleException ex) when (ex.Number == UniqueConstraintViolated)
        {
            throw new DuplicateRateException(rate.Key, ex);
        }
    }

    public async Task<int> DeleteAsync(
        RateKey key,
        RateVersion expected,
        CancellationToken cancellationToken = default)
    {
        // Same concurrency check as the update: the row goes only while it
        // still holds the version the confirmation was built from.
        var sql = $"DELETE FROM {Table} WHERE {KeyPredicate} AND UPD_TS = :expectedUpdatedAt";

        var parameters = KeyParameters(key);
        parameters.Add("expectedUpdatedAt", expected.ToTimestamp(), DbType.DateTime);

        using var connection = await _connectionFactory.OpenConnectionAsync(cancellationToken);

        return await connection.ExecuteAsync(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
    }

    // DbType.Date keeps the date columns bound as Oracle DATE. Left to infer,
    // a DateTime binds as TIMESTAMP, which makes Oracle convert the column and
    // gives up the index the midnight constraint earned.
    private static DynamicParameters KeyParameters(RateKey key)
    {
        var parameters = new DynamicParameters();
        parameters.Add("name", key.Name, DbType.String);
        parameters.Add("effectiveDate", ToDateTime(key.EffectiveDate), DbType.Date);
        return parameters;
    }

    private static DynamicParameters RateParameters(Rate rate)
    {
        var parameters = new DynamicParameters();
        parameters.Add("name", rate.Name, DbType.String);
        parameters.Add("amount", rate.Amount, DbType.Decimal);
        parameters.Add("effectiveDate", ToDateTime(rate.EffectiveDate), DbType.Date);
        parameters.Add("cancelDate", ToDateTime(rate.CancelDate), DbType.Date);
        return parameters;
    }

    private static DateTime ToDateTime(DateOnly date) => date.ToDateTime(TimeOnly.MinValue);

    private sealed class RateRow
    {
        public string? Name { get; init; }

        public decimal? Amount { get; init; }

        public DateTime? EffectiveDate { get; init; }

        public DateTime? CancelDate { get; init; }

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

        public RateSnapshot? ToSnapshot() =>
            ToRate() is { } rate
                ? new RateSnapshot(rate, RateVersion.FromTimestamp(UpdatedAt))
                : null;
    }
}
