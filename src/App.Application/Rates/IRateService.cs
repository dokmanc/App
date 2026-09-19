using RazorApp.Domain;

namespace RazorApp.Application.Rates;

public interface IRateService
{
    Task<RateListResult> GetRatesAsync(string? nameFilter, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the row an edit form is about to show, along with the version that
    /// form must post back.
    /// </summary>
    Task<RateSnapshot?> GetRateAsync(RateKey key, CancellationToken cancellationToken = default);

    Task<RateSaveResult> CreateAsync(Rate rate, CancellationToken cancellationToken = default);

    /// <param name="expected">Version the form was loaded with.</param>
    Task<RateSaveResult> UpdateAsync(
        RateKey originalKey,
        Rate rate,
        RateVersion expected,
        CancellationToken cancellationToken = default);

    /// <param name="expected">Version the confirmation was built from.</param>
    Task<RateSaveResult> DeleteAsync(
        RateKey key,
        RateVersion expected,
        CancellationToken cancellationToken = default);
}
