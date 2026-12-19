namespace App.Domain;

/// <summary>
/// Identifies a rate row. Rates are effective dated, so a name may appear once
/// per effective date.
/// </summary>
/// <param name="Name">Name of the item.</param>
/// <param name="EffectiveDate">Date on which the rate takes effect.</param>
public sealed record RateKey(string Name, DateOnly EffectiveDate);
