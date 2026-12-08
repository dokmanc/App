namespace App.Domain;

/// <summary>
/// Identifies a rate row. Rates are effective dated, so a name may appear once
/// per effective date.
/// </summary>
public sealed record RateKey(string Name, DateOnly EffectiveDate);
