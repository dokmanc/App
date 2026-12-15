namespace App.Domain;

public sealed record Rate(string Name, decimal Amount, DateOnly EffectiveDate, DateOnly CancelDate)
{
    /// <summary>
    /// Gets the key used by this component.
    /// </summary>
    public RateKey Key => new(Name, EffectiveDate);

    /// <summary>
    /// Gets the never cancels used by this component.
    /// </summary>
    public bool NeverCancels => RateRules.IsNeverCancels(CancelDate);
}
