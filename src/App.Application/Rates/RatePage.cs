using App.Domain;

namespace App.Application.Rates;

/// <summary>
/// Rates that carry a usable key, plus the count of rows skipped because
/// RATE_NAME or EFF_DT was null and the row cannot be identified.
/// </summary>
public sealed record RatePage(IReadOnlyList<Rate> Rates, int UnkeyedRows)
{
    /// <summary>
    /// Gets the empty used by this component.
    /// </summary>
    public static RatePage Empty { get; } = new([], 0);
}
