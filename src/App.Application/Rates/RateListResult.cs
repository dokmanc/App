using App.Domain;

namespace App.Application.Rates;

public sealed record RateListResult(
    IReadOnlyList<Rate> Rates,
    string? Error)
{
    /// <summary>
    /// Creates a successful list result.
    /// </summary>
    public static RateListResult From(IReadOnlyList<Rate> rates) => new(rates, null);

    /// <summary>
    /// Creates a failure result for non-validation persistence errors.
    /// </summary>
    /// <param name="error">The error parameter.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static RateListResult Failed(string error) => new([], error);
}
