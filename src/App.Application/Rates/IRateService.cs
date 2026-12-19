using App.Domain;

namespace App.Application.Rates;

/// <summary>
/// Defines the contract for rate service.
/// </summary>
public interface IRateService
{
    /// <summary>
    /// Gets rates.
    /// </summary>
    /// <param name="nameFilter">The name filter supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    Task<RateListResult> GetRatesAsync(string? nameFilter, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the row an edit form is about to show, along with the version that
    /// form must post back.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="key">Key identifying the target item.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task<RateSnapshot?> GetRateAsync(RateKey key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new rate.
    /// </summary>
    /// <param name="rate">Rate to process.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    Task<RateSaveResult> CreateAsync(Rate rate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates the rate if the stored version still matches.
    /// </summary>
    /// <param name="originalKey">The key of the row being updated.</param>
    /// <param name="rate">The values to write.</param>
    /// <param name="expected">The version the row must still have.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    Task<RateSaveResult> UpdateAsync(
        RateKey originalKey,
        Rate rate,
        RateVersion expected,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the rate if the stored version still matches.
    /// </summary>
    /// <param name="key">The key of the row to delete.</param>
    /// <param name="expected">The version the row must still have.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    Task<RateSaveResult> DeleteAsync(
        RateKey key,
        RateVersion expected,
        CancellationToken cancellationToken = default);
}
