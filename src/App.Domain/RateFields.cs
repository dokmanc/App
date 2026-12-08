namespace App.Domain;

/// <summary>
/// Field names shared by rule violations and the web form so violations map
/// straight onto ModelState entries.
/// </summary>
public static class RateFields
{
    public const string Name = nameof(Rate.Name);
    public const string Amount = nameof(Rate.Amount);
    public const string EffectiveDate = nameof(Rate.EffectiveDate);
    public const string CancelDate = nameof(Rate.CancelDate);
}
