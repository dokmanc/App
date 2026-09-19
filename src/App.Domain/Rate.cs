namespace RazorApp.Domain;

/// <summary>
/// Identifies a rate row. Rates are effective dated, so a name may appear once
/// per effective date.
/// </summary>
public sealed record RateKey(string Name, DateOnly EffectiveDate);

public sealed record Rate(string Name, decimal Amount, DateOnly EffectiveDate, DateOnly CancelDate)
{
    public RateKey Key => new(Name, EffectiveDate);

    public bool NeverCancels => RateRules.IsNeverCancels(CancelDate);
}
