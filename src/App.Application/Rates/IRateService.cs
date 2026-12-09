using App.Domain;

namespace App.Application.Rates;

public interface IRateService
{
    Task<RateListResult> GetRatesAsync(string? nameFilter, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the row an edit form is about to show, along with the version that
    /// form must post back.
    /// </summary>
    Task<RateSnapshot?> GetRateAsync(RateKey key, CancellationToken cancellationToken = default);

    Task<RateSaveResult> CreateAsync(Rate rate, CancellationToken cancellationToken = default);

    /// <param name="originalKey">The key of the row being updated.</param>
    /// <param name="rate">The values to write.</param>
    /// <param name="expected">The version the row must still have.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    Task<RateSaveResult> UpdateAsync(
        RateKey originalKey,
        Rate rate,
        RateVersion expected,
        CancellationToken cancellationToken = default);

    /// <param name="key">The key of the row to delete.</param>
    /// <param name="expected">The version the row must still have.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    Task<RateSaveResult> DeleteAsync(
        RateKey key,
        RateVersion expected,
        CancellationToken cancellationToken = default);
}
