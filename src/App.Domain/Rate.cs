namespace App.Domain;

/// <summary>
/// Represents a rate.
/// </summary>
/// <param name="Name">Name of the item.</param>
/// <param name="Amount">Monetary amount of the rate.</param>
/// <param name="EffectiveDate">Date on which the rate takes effect.</param>
/// <param name="CancelDate">Date on which the rate ends, or the never-cancels sentinel.</param>
public sealed record Rate(string Name, decimal Amount, DateOnly EffectiveDate, DateOnly CancelDate)
{
    /// <summary>
    /// Gets the key used by this component.
    /// </summary>
    public RateKey Key => new(this.Name, this.EffectiveDate);

    /// <summary>
    /// Gets a value indicating whether the rate has the never-cancels sentinel date.
    /// </summary>
    public bool NeverCancels => RateRules.IsNeverCancels(this.CancelDate);
}
