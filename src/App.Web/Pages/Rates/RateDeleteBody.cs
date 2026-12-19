namespace App.Web.Pages.Rates;

/// <summary>
/// What the delete dialog swaps in: the confirmation plus the list state it has
/// to post back so the list keeps its filter and scroll position.
/// </summary>
/// <param name="Delete">The delete supplied to the operation.</param>
/// <param name="Search">The search supplied to the operation.</param>
/// <param name="Scroll">The scroll supplied to the operation.</param>
public sealed record RateDeleteBody(RateDeleteFormModel Delete, string? Search, int Scroll);
