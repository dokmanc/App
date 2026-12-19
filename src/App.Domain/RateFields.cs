namespace App.Domain;

/// <summary>
/// Field names shared by rule violations and the web form so violations map
/// straight onto ModelState entries.
/// </summary>
public static class RateFields
{
    /// <summary>
    /// The name.
    /// </summary>
    public const string Name = nameof(Rate.Name);

    /// <summary>
    /// The amount.
    /// </summary>
    public const string Amount = nameof(Rate.Amount);

    /// <summary>
    /// The effective date.
    /// </summary>
    public const string EffectiveDate = nameof(Rate.EffectiveDate);

    /// <summary>
    /// The cancel date.
    /// </summary>
    public const string CancelDate = nameof(Rate.CancelDate);
}
