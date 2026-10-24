using App.Domain;

namespace App.Web.Pages.Rates;

/// <summary>
/// Confirmation state for deleting a rate. Built from a fresh read so the
/// dialog shows current values and posts the version they were read at.
/// </summary>
public sealed class RateDeleteFormModel
{
    /// <summary>
    /// Gets or sets the name used by this rate delete form model.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets the effective date used by this rate delete form model.
    /// </summary>
    public DateOnly? EffectiveDate { get; set; }

    /// <summary>Version the confirmation was built from.</summary>
    public string? Version { get; set; }

    /// <summary>
    /// Gets or sets the amount used by this rate delete form model.
    /// </summary>
    public decimal? Amount { get; set; }

    /// <summary>
    /// Gets or sets the cancel date used by this rate delete form model.
    /// </summary>
    public DateOnly? CancelDate { get; set; }

    /// <summary>
    /// Gets or sets the never-cancels used by this rate delete form model.
    /// </summary>
    public bool NeverCancels { get; set; }

    /// <summary>Another session changed the row, so it was left alone.</summary>
    public bool Conflict { get; set; }

    /// <summary>The row is gone, so there is nothing left to confirm.</summary>
    public bool Missing { get; set; }

    /// <summary>
    /// Gets or sets the stalemessage used by this rate delete form model.
    /// </summary>
    public string? StaleMessage { get; set; }

    /// <summary>Where the alert's reload link points without scripting.</summary>
    public string? ReloadUrl { get; set; }

    /// <summary>
    /// Gets the loaded version.
    /// </summary>
    public RateVersion LoadedVersion => RateVersion.Parse(Version);

    /// <summary>
    /// Gets the key.
    /// </summary>
    public RateKey? Key =>
        string.IsNullOrWhiteSpace(Name) || EffectiveDate is null
            ? null
            : new RateKey(Name, EffectiveDate.Value);

    /// <summary>
    /// Executes from snapshot.
    /// </summary>
    /// <param name="snapshot">The snapshot value.</param>
    /// <returns>The operation result.</returns>
    public static RateDeleteFormModel FromSnapshot(RateSnapshot snapshot)
    {
        Rate rate = snapshot.Rate;

        return new RateDeleteFormModel
        {
            Name = rate.Name,
            EffectiveDate = rate.EffectiveDate,
            Version = snapshot.Version.ToToken(),
            Amount = rate.Amount,
            CancelDate = rate.NeverCancels ? null : rate.CancelDate,
            NeverCancels = rate.NeverCancels
        };
    }
}
