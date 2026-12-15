using App.Domain;

namespace App.Application.Abstractions;

public interface IRateRepository
{
    Task<IReadOnlyList<Rate>> ListAsync(string? nameFilter, CancellationToken cancellationToken = default);

    /// <summary>The row and the version it was read at, or null when it is gone.</summary>
    Task<RateSnapshot?> FindAsync(RateKey key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Number of rows matching the key. Writes use this to report a row that is
    /// gone and, should the key constraint ever be missing, to refuse a write
    /// that would touch more than one row.
    /// </summary>
    Task<int> CountAsync(RateKey key, CancellationToken cancellationToken = default);

    /// <exception cref="App.Application.Rates.DuplicateRateException">The key already exists.</exception>
    Task<int> InsertAsync(Rate rate, RateVersion version, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes the row only while it still carries <paramref name="expected"/>.
    /// Zero rows affected means the row was deleted or saved by someone else,
    /// which the caller tells apart with a follow-up read.
    /// </summary>
    /// <exception cref="App.Application.Rates.DuplicateRateException">The new key already exists.</exception>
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
    Task<int> DeleteAsync(
        RateKey key,
        RateVersion expected,
        CancellationToken cancellationToken = default);
}
