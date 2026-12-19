using App.Domain;

namespace App.Application.Rates;

/// <summary>
/// Represents a rate list result.
/// </summary>
/// <param name="Rates">The rates supplied to the operation.</param>
/// <param name="Error">The error supplied to the operation.</param>
public sealed record RateListResult(
    IReadOnlyList<Rate> Rates,
    string? Error)
{
    /// <summary>
    /// Creates a successful list result.
    /// </summary>
    /// <returns>The result of from.</returns>
    /// <param name="rates">The rates supplied to the operation.</param>
    public static RateListResult From(IReadOnlyList<Rate> rates) => new(rates, null);

    /// <summary>
    /// Creates a failure result for non-validation persistence errors.
    /// </summary>
    /// <param name="error">The error supplied to the operation.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static RateListResult Failed(string error) => new([], error);
}
