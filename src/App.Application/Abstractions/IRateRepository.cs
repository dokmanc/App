using App.Domain;

namespace App.Application.Abstractions;

/// <summary>
/// Defines the contract for rate repository.
/// </summary>
public interface IRateRepository
{
    /// <summary>
    /// Lists the available records.
    /// </summary>
    /// <param name="nameFilter">The name filter supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    Task<IReadOnlyList<Rate>> ListAsync(string? nameFilter, CancellationToken cancellationToken = default);

    /// <summary>The row and the version it was read at, or null when it is gone.</summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="key">Key identifying the target item.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task<RateSnapshot?> FindAsync(RateKey key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Number of rows matching the key. Writes use this to report a row that is
    /// gone and, should the key constraint ever be missing, to refuse a write
    /// that would touch more than one row.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="key">Key identifying the target item.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task<int> CountAsync(RateKey key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Inserts a rate with its initial version.
    /// </summary>
    /// <exception cref="App.Application.Rates.DuplicateRateException">The key already exists.</exception>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="rate">Rate to process.</param>
    /// <param name="version">The version supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task<int> InsertAsync(Rate rate, RateVersion version, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes the row only while it still carries <paramref name="expected"/>.
    /// Zero rows affected means the row was deleted or saved by someone else,
    /// which the caller tells apart with a follow-up read.
    /// </summary>
    /// <exception cref="App.Application.Rates.DuplicateRateException">The new key already exists.</exception>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="originalKey">The original key supplied to the operation.</param>
    /// <param name="rate">Rate to process.</param>
    /// <param name="expected">The expected supplied to the operation.</param>
    /// <param name="next">The next supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task<int> UpdateAsync(
        RateKey originalKey,
        Rate rate,
        RateVersion expected,
        RateVersion next,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes the row only while it still carries <paramref name="expected"/>,
    /// so a row that changed since the confirmation was shown is left alone.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="key">Key identifying the target item.</param>
    /// <param name="expected">The expected supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task<int> DeleteAsync(
        RateKey key,
        RateVersion expected,
        CancellationToken cancellationToken = default);
}
