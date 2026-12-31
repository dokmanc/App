using App.Application.Abstractions;
using App.Domain;

namespace App.Tests.Rates;

/// <summary>
/// Represents a stub rate repository.
/// </summary>
internal sealed class StubRateRepository : IRateRepository
{
    /// <summary>
    /// Gets or sets the rates.
    /// </summary>
    public IReadOnlyList<Rate> Rates { get; set; } = [];

    /// <summary>
    /// Gets or sets the snapshot.
    /// </summary>
    public RateSnapshot? Snapshot { get; set; }

    /// <summary>
    /// Gets or sets the find result.
    /// </summary>
    public RateSnapshot? FindResult { get; set; }

    /// <summary>
    /// Gets or sets the count result.
    /// </summary>
    public int CountResult { get; set; }

    /// <summary>
    /// Gets or sets the insert result.
    /// </summary>
    public int InsertResult { get; set; } = 1;

    /// <summary>
    /// Gets or sets the update result.
    /// </summary>
    public int UpdateResult { get; set; } = 1;

    /// <summary>
    /// Gets or sets the delete result.
    /// </summary>
    public int DeleteResult { get; set; } = 1;

    /// <summary>
    /// Gets or sets a value indicating whether throw on find.
    /// </summary>
    public bool ThrowOnFind { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether throw on delete.
    /// </summary>
    public bool ThrowOnDelete { get; set; }

    /// <summary>
    /// Gets the insert calls.
    /// </summary>
    public int InsertCalls { get; private set; }

    /// <summary>
    /// Gets the update calls.
    /// </summary>
    public int UpdateCalls { get; private set; }

    /// <summary>
    /// Gets the last name filter.
    /// </summary>
    public string? LastNameFilter { get; private set; }

    /// <summary>
    /// Gets the inserted rate.
    /// </summary>
    public Rate? InsertedRate { get; private set; }

    /// <summary>
    /// Gets the inserted version.
    /// </summary>
    public RateVersion? InsertedVersion { get; private set; }

    /// <summary>
    /// Lists the available records.
    /// </summary>
    /// <param name="nameFilter">The name filter supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    public Task<IReadOnlyList<Rate>> ListAsync(string? nameFilter, CancellationToken cancellationToken = default)
    {
        this.LastNameFilter = nameFilter;
        return Task.FromResult(this.Rates);
    }

    /// <summary>
    /// Finds the record matching the supplied key.
    /// </summary>
    /// <param name="key">Key identifying the target item.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    public Task<RateSnapshot?> FindAsync(RateKey key, CancellationToken cancellationToken = default)
    {
        if (this.ThrowOnFind)
        {
            throw new InvalidOperationException("find failed");
        }

        return Task.FromResult(this.FindResult ?? this.Snapshot);
    }

    /// <summary>
    /// Counts records matching the supplied key.
    /// </summary>
    /// <param name="key">Key identifying the target item.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    public Task<int> CountAsync(RateKey key, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(this.CountResult);
    }

    /// <summary>
    /// Inserts the supplied rate and version.
    /// </summary>
    /// <param name="rate">Rate to process.</param>
    /// <param name="version">The version supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    public Task<int> InsertAsync(Rate rate, RateVersion version, CancellationToken cancellationToken = default)
    {
        this.InsertCalls++;
        this.InsertedRate = rate;
        this.InsertedVersion = version;
        return Task.FromResult(this.InsertResult);
    }

    /// <summary>
    /// Updates the existing rate.
    /// </summary>
    /// <param name="originalKey">The original key supplied to the operation.</param>
    /// <param name="rate">Rate to process.</param>
    /// <param name="expected">The expected supplied to the operation.</param>
    /// <param name="next">The next supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    public Task<int> UpdateAsync(
        RateKey originalKey,
        Rate rate,
        RateVersion expected,
        RateVersion next,
        CancellationToken cancellationToken = default)
    {
        this.UpdateCalls++;
        return Task.FromResult(this.UpdateResult);
    }

    /// <summary>
    /// Deletes the specified rate.
    /// </summary>
    /// <param name="key">Key identifying the target item.</param>
    /// <param name="expected">The expected supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    public Task<int> DeleteAsync(RateKey key, RateVersion expected, CancellationToken cancellationToken = default)
    {
        if (this.ThrowOnDelete)
        {
            throw new InvalidOperationException("delete failed");
        }

        return Task.FromResult(this.DeleteResult);
    }
}
