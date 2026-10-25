using System.Globalization;
using App.Application.Abstractions;
using App.Application.Rates;
using App.Domain;
using Microsoft.Extensions.Logging.Abstractions;

namespace App.Tests.Rates;

public class RateServiceTests
{
    [Fact]
    public async Task GetRatesAsync_ReturnsRepositoryPageAndTrimsFilter()
    {
        RatePage page = new(
        [
            new Rate("Alpha", 10m, new DateOnly(2026, 1, 10), new DateOnly(2026, 1, 20)),
            new Rate("Beta", 12m, new DateOnly(2026, 2, 1), new DateOnly(2026, 2, 15))
        ],
        2);
        StubRateRepository repository = new() { Page = page };
        RateService service = CreateService(repository);

        RateListResult result = await service.GetRatesAsync("  alpha  ");

        Assert.Equal("alpha", repository.LastNameFilter);
        Assert.Equal(page.Rates, result.Rates);
        Assert.Equal(page.UnkeyedRows, result.UnkeyedRows);
        Assert.Null(result.Error);
    }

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

    [Fact]
    public async Task GetRateAsync_ReturnsNullWhenRepositoryThrows()
    {
        StubRateRepository repository = new() { ThrowOnFind = true };
        RateService service = CreateService(repository);

        RateSnapshot? result = await service.GetRateAsync(new RateKey("Alpha", new DateOnly(2026, 1, 10)));

        Assert.Null(result);
    }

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

    [Fact]
    public async Task CreateAsync_RejectsDuplicateKeys()
    {
        StubRateRepository repository = new() { CountResult = 1 };
        RateService service = CreateService(repository);
        Rate rate = CreateValidRate();

        RateSaveResult result = await service.CreateAsync(rate);

        Assert.Equal(RateSaveStatus.Invalid, result.Status);
        Assert.Contains(result.Violations, violation =>
            violation.Field == RateFields.EffectiveDate &&
            violation.Message.Contains("already has an effective date", StringComparison.Ordinal));
        Assert.Equal(0, repository.InsertCalls);
    }

    [Fact]
    public async Task CreateAsync_InsertsWhenRateIsValid()
    {
        StubRateRepository repository = new() { CountResult = 0 };
        RateService service = CreateService(repository);
        Rate rate = CreateValidRate();

        RateSaveResult result = await service.CreateAsync(rate);

        Assert.True(result.Succeeded);
        Assert.Equal(1, repository.InsertCalls);
        Assert.Equal(rate, repository.InsertedRate);
        Assert.True(repository.InsertedVersion!.HasValue);
    }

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

    private static Rate CreateValidRate(string name = "Alpha") =>
        new(name, 10m, new DateOnly(2026, 1, 10), new DateOnly(2026, 2, 10));

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class StubRateRepository : IRateRepository
    {
        public RatePage? Page { get; set; }
        public RateSnapshot? Snapshot { get; set; }
        public RateSnapshot? FindResult { get; set; }
        public int CountResult { get; set; }
        public int InsertResult { get; set; } = 1;
        public int UpdateResult { get; set; } = 1;
        public int DeleteResult { get; set; } = 1;
        public bool ThrowOnFind { get; set; }
        public bool ThrowOnDelete { get; set; }
        public int InsertCalls { get; private set; }
        public int UpdateCalls { get; private set; }
        public string? LastNameFilter { get; private set; }
        public Rate? InsertedRate { get; private set; }
        public RateVersion? InsertedVersion { get; private set; }

        public Task<RatePage> ListAsync(string? nameFilter, CancellationToken cancellationToken = default)
        {
            LastNameFilter = nameFilter;
            return Task.FromResult(Page ?? RatePage.Empty);
        }

        public Task<RateSnapshot?> FindAsync(RateKey key, CancellationToken cancellationToken = default)
        {
            if (ThrowOnFind)
            {
                throw new InvalidOperationException("find failed");
            }

            return Task.FromResult(FindResult ?? Snapshot);
        }

        public Task<int> CountAsync(RateKey key, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(CountResult);
        }

        public Task<int> InsertAsync(Rate rate, RateVersion version, CancellationToken cancellationToken = default)
        {
            InsertCalls++;
            InsertedRate = rate;
            InsertedVersion = version;
            return Task.FromResult(InsertResult);
        }

        public Task<int> UpdateAsync(
            RateKey originalKey,
            Rate rate,
            RateVersion expected,
            RateVersion next,
            CancellationToken cancellationToken = default)
        {
            UpdateCalls++;
            return Task.FromResult(UpdateResult);
        }

        public Task<int> DeleteAsync(RateKey key, RateVersion expected, CancellationToken cancellationToken = default)
        {
            if (ThrowOnDelete)
            {
                throw new InvalidOperationException("delete failed");
            }

            return Task.FromResult(DeleteResult);
        }
    }
}
