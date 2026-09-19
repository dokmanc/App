namespace RazorApp.Web.Pages.Rates;

/// <summary>
/// What the delete dialog swaps in: the confirmation plus the list state it has
/// to post back so the list keeps its filter and scroll position.
/// </summary>
public sealed record RateDeleteBody(RateDeleteFormModel Delete, string? Search, int Scroll);
