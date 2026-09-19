using RazorApp.Domain;

namespace RazorApp.Application.Rates;

public sealed record RateListResult(
    IReadOnlyList<Rate> Rates,
    int UnkeyedRows,
    string? Error)
{
    public static RateListResult From(RatePage page) => new(page.Rates, page.UnkeyedRows, null);

    public static RateListResult Failed(string error) => new([], 0, error);
}
