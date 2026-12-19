using System.Globalization;
using App.Application.Abstractions;
using App.Application.Rates;
using App.Domain;
using Microsoft.Extensions.Logging.Abstractions;

namespace App.Tests.Rates;

/// <summary>
/// Tests rate service behavior.
/// </summary>
public class RateServiceTests
{
    /// <summary>
    /// Verifies that <c>GetRatesAsync</c> returns repository page and trims filter.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task GetRatesAsync_ReturnsRepositoryPageAndTrimsFilter()
    {
        IReadOnlyList<Rate> rates =
        [
            new("Alpha", 10m, new DateOnly(2026, 1, 10), new DateOnly(2026, 1, 20)),
            new("Beta", 12m, new DateOnly(2026, 2, 1), new DateOnly(2026, 2, 15)),
        ];
        StubRateRepository repository = new() { Rates = rates };
        RateService service = CreateService(repository);

        RateListResult result = await service.GetRatesAsync("  alpha  ");

        Assert.Equal("alpha", repository.LastNameFilter);
        Assert.Equal(rates, result.Rates);
        Assert.Null(result.Error);
    }

    /// <summary>
    /// Verifies that <c>GetRateAsync</c> returns snapshot from repository.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task GetRateAsync_ReturnsSnapshotFromRepository()
    {
        RateSnapshot snapshot = new(
            new Rate("Alpha", 10m, new DateOnly(2026, 1, 10), new DateOnly(2026, 1, 20)),
            RateVersion.Stamp(new DateTimeOffset(2026, 1, 10, 12, 0, 0, TimeSpan.Zero)));
        StubRateRepository repository = new() { Snapshot = snapshot };
        RateService service = CreateService(repository);

        RateSnapshot? result = await service.GetRateAsync(snapshot.Rate.Key);

        Assert.Equal(snapshot, result);
    }

    /// <summary>
    /// Verifies that <c>GetRateAsync</c> returns null when repository throws.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task GetRateAsync_ReturnsNullWhenRepositoryThrows()
    {
        StubRateRepository repository = new() { ThrowOnFind = true };
        RateService service = CreateService(repository);

        RateSnapshot? result = await service.GetRateAsync(new RateKey("Alpha", new DateOnly(2026, 1, 10)));

        Assert.Null(result);
    }

    /// <summary>
    /// Verifies that <c>CreateAsync</c> rejects invalid business rules before writing.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task CreateAsync_RejectsInvalidBusinessRulesBeforeWriting()
    {
        StubRateRepository repository = new();
        RateService service = CreateService(repository);
        Rate rate = new("Alpha", 10m, new DateOnly(2026, 1, 10), new DateOnly(2026, 1, 9));

        RateSaveResult result = await service.CreateAsync(rate);

        Assert.Equal(RateSaveStatus.Invalid, result.Status);
        Assert.Contains(result.Violations, violation =>
            violation.Field == RateFields.CancelDate &&
            violation.Message == RateRules.CancelAfterEffectiveMessage);
        Assert.Equal(0, repository.InsertCalls);
    }

    /// <summary>
    /// Verifies that <c>CreateAsync</c> rejects duplicate keys.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task CreateAsync_RejectsDuplicateKeys()
    {
        StubRateRepository repository = new() { CountResult = 1 };
        RateService service = CreateService(repository);
        Rate rate = CreateValidRate("Alpha");

        RateSaveResult result = await service.CreateAsync(rate);

        Assert.Equal(RateSaveStatus.Invalid, result.Status);
        Assert.Contains(result.Violations, violation =>
            violation.Field == RateFields.EffectiveDate &&
            violation.Message.Contains("already has an effective date", StringComparison.Ordinal));
        Assert.Equal(0, repository.InsertCalls);
    }

    /// <summary>
    /// Verifies that inserts when rate is valid.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task CreateAsync_InsertsWhenRateIsValid()
    {
        StubRateRepository repository = new() { CountResult = 0 };
        RateService service = CreateService(repository);
        Rate rate = CreateValidRate("Alpha");

        RateSaveResult result = await service.CreateAsync(rate);

        Assert.True(result.Succeeded);
        Assert.Equal(1, repository.InsertCalls);
        Assert.Equal(rate, repository.InsertedRate);
        Assert.True(repository.InsertedVersion!.HasValue);
    }

    /// <summary>
    /// Verifies that <c>UpdateAsync</c> rejects renaming an existing rate.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task UpdateAsync_RejectsRenamingAnExistingRate()
    {
        StubRateRepository repository = new();
        RateService service = CreateService(repository);
        RateKey originalKey = new("Alpha", new DateOnly(2026, 1, 10));
        Rate rate = new("Beta", 10m, originalKey.EffectiveDate, new DateOnly(2026, 2, 10));
        RateVersion expected = RateVersion.Stamp(new DateTimeOffset(2026, 1, 9, 9, 0, 0, TimeSpan.Zero));

        RateSaveResult result = await service.UpdateAsync(originalKey, rate, expected);

        Assert.Equal(RateSaveStatus.Invalid, result.Status);
        Assert.Contains(result.Violations, violation =>
            violation.Field == RateFields.Name &&
            violation.Message == RateRules.NameImmutableMessage);
        Assert.Equal(0, repository.UpdateCalls);
    }

    /// <summary>
    /// Verifies that <c>UpdateAsync</c> reports conflict when no rows were updated.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task UpdateAsync_ReportsConflictWhenNoRowsWereUpdated()
    {
        StubRateRepository repository = new() { UpdateResult = 0 };
        RateService service = CreateService(repository);
        RateKey originalKey = new("Alpha", new DateOnly(2026, 1, 10));
        Rate rate = CreateValidRate("Alpha");
        RateVersion expected = RateVersion.Stamp(new DateTimeOffset(2026, 1, 9, 9, 0, 0, TimeSpan.Zero));
        repository.FindResult = new RateSnapshot(rate, RateVersion.Stamp(new DateTimeOffset(2026, 1, 9, 10, 0, 0, TimeSpan.Zero)));

        RateSaveResult result = await service.UpdateAsync(originalKey, rate, expected);

        Assert.Equal(RateSaveStatus.Conflict, result.Status);
        Assert.Equal("This rate was changed by someone else since you opened it. Your changes were not saved.", result.Error);
    }

    /// <summary>
    /// Verifies that <c>DeleteAsync</c> reports missing when row is already gone.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task DeleteAsync_ReportsMissingWhenRowIsAlreadyGone()
    {
        StubRateRepository repository = new() { DeleteResult = 0 };
        RateService service = CreateService(repository);
        RateKey key = new("Alpha", new DateOnly(2026, 1, 10));
        RateVersion expected = RateVersion.Stamp(new DateTimeOffset(2026, 1, 9, 9, 0, 0, TimeSpan.Zero));

        RateSaveResult result = await service.DeleteAsync(key, expected);

        Assert.Equal(RateSaveStatus.Missing, result.Status);
        Assert.Equal("This rate had already been deleted by someone else.", result.Error);
    }

    /// <summary>
    /// Verifies that <c>DeleteAsync</c> reports failure when repository throws.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    [Fact]
    public async Task DeleteAsync_ReportsFailureWhenRepositoryThrows()
    {
        StubRateRepository repository = new() { ThrowOnDelete = true };
        RateService service = CreateService(repository);
        RateKey key = new("Alpha", new DateOnly(2026, 1, 10));
        RateVersion expected = RateVersion.Stamp(new DateTimeOffset(2026, 1, 9, 9, 0, 0, TimeSpan.Zero));

        RateSaveResult result = await service.DeleteAsync(key, expected);

        Assert.Equal(RateSaveStatus.Failed, result.Status);
        Assert.Equal("The rate could not be deleted. See the Logs page for details.", result.Error);
    }

    /// <summary>
    /// Verifies that round trips token and timestamp.
    /// </summary>
    [Fact]
    public void RateVersion_RoundTripsTokenAndTimestamp()
    {
        DateTimeOffset now = new(2026, 10, 12, 8, 15, 30, TimeSpan.Zero);
        RateVersion version = RateVersion.Stamp(now);
        DateTime expected = new(2026, 10, 12, 8, 15, 30, DateTimeKind.Unspecified);

        Assert.True(version.HasValue);
        Assert.Equal(expected, version.ToTimestamp());
        Assert.Equal(version, RateVersion.FromTimestamp(version.ToTimestamp()));
        Assert.Equal(version, RateVersion.Parse(version.ToToken()));
        Assert.Equal(RateVersion.None, RateVersion.FromTimestamp(null));
        Assert.Equal(RateVersion.None, RateVersion.Parse("not-a-number"));
        Assert.Equal(version.Ticks.ToString(CultureInfo.InvariantCulture), version.ToToken());
    }

    private static RateService CreateService(IRateRepository repository)
        => new(repository, new FixedTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)), NullLogger<RateService>.Instance);

    private static Rate CreateValidRate(string name) =>
        new(name, 10m, new DateOnly(2026, 1, 10), new DateOnly(2026, 2, 10));
}
