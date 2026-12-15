using App.Application.Abstractions;
using App.Domain;

namespace App.Tests.Rates;

internal sealed class StubRateRepository : IRateRepository
{
    public IReadOnlyList<Rate> Rates { get; set; } = [];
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

    public Task<IReadOnlyList<Rate>> ListAsync(string? nameFilter, CancellationToken cancellationToken = default)
    {
        LastNameFilter = nameFilter;
        return Task.FromResult(Rates);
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
