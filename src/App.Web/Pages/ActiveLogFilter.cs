namespace App.Web.Pages;

/// <summary>
/// Represents an active log filter.
/// </summary>
/// <param name="Label">The label supplied to the operation.</param>
/// <param name="Value">The value supplied to the operation.</param>
/// <param name="QueryName">The query name supplied to the operation.</param>
public sealed record ActiveLogFilter(string Label, string Value, string QueryName);
