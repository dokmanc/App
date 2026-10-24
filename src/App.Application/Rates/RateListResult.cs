using App.Domain;

namespace App.Application.Rates;

public sealed record RateListResult(
    IReadOnlyList<Rate> Rates,
    int UnkeyedRows,
    string? Error)
{
    /// <summary>
    /// Executes from.
    /// </summary>
    /// <param name="page">The page value.</param>
    /// <returns>The computed result.</returns>
    public static RateListResult From(RatePage page) => new(page.Rates, page.UnkeyedRows, null);

    /// <summary>
    /// Executes failed.
    /// </summary>
    /// <param name="error">The error value.</param>
    /// <returns>The computed result.</returns>
    public static RateListResult Failed(string error) => new([], 0, error);
}
