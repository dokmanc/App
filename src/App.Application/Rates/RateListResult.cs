using App.Domain;

namespace App.Application.Rates;

public sealed record RateListResult(
    IReadOnlyList<Rate> Rates,
    int UnkeyedRows,
    string? Error)
{
    /// <summary>
    /// Creates a result object from repository page data.
    /// </summary>
    /// <param name="page">The page parameter.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static RateListResult From(RatePage page) => new(page.Rates, page.UnkeyedRows, null);

    /// <summary>
    /// Creates a failure result for non-validation persistence errors.
    /// </summary>
    /// <param name="error">The error parameter.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static RateListResult Failed(string error) => new([], 0, error);
}
