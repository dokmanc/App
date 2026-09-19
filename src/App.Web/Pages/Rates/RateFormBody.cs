namespace RazorApp.Web.Pages.Rates;

/// <summary>
/// What the rate dialog swaps in: the form plus the list state it has to post
/// back so the list keeps its filter and scroll position.
/// </summary>
public sealed record RateFormBody(RateFormModel Form, string? Search, int Scroll);
