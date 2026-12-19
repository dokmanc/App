namespace App.Web.Pages.Rates;

/// <summary>
/// What the rate dialog swaps in: the form plus the list state it has to post
/// back so the list keeps its filter and scroll position.
/// </summary>
/// <param name="Form">The form supplied to the operation.</param>
/// <param name="Search">The search supplied to the operation.</param>
/// <param name="Scroll">The scroll supplied to the operation.</param>
public sealed record RateFormBody(RateFormModel Form, string? Search, int Scroll);
