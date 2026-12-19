using App.Domain;

namespace App.Web.Pages.Rates;

/// <summary>
/// Confirmation state for deleting a rate. Built from a fresh read so the
/// dialog shows current values and posts the version they were read at.
/// </summary>
public sealed class RateDeleteFormModel
{
    /// <summary>
    /// Gets or sets the name used for page input and rendering state.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets the effective date used for page input and rendering state.
    /// </summary>
    public DateOnly? EffectiveDate { get; set; }

    /// <summary>Gets or sets version the confirmation was built from.</summary>
    public string? Version { get; set; }

    /// <summary>
    /// Gets or sets the amount used for page input and rendering state.
    /// </summary>
    public decimal? Amount { get; set; }

    /// <summary>
    /// Gets or sets the cancel date used for page input and rendering state.
    /// </summary>
    public DateOnly? CancelDate { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether gets or sets the never cancels used for page input and rendering state.
    /// </summary>
    public bool NeverCancels { get; set; }

    /// <summary>Gets or sets a value indicating whether another session changed the row, so it was left alone.</summary>
    public bool Conflict { get; set; }

    /// <summary>Gets or sets a value indicating whether the row is gone, so there is nothing left to confirm.</summary>
    public bool Missing { get; set; }

    /// <summary>
    /// Gets or sets the stale message used for page input and rendering state.
    /// </summary>
    public string? StaleMessage { get; set; }

    /// <summary>Gets or sets where the alert's reload link points without scripting.</summary>
    public string? ReloadUrl { get; set; }

    /// <summary>
    /// Gets the loaded version exposed to the Razor page.
    /// </summary>
    public RateVersion LoadedVersion => RateVersion.Parse(this.Version);

    /// <summary>
    /// Gets the key exposed to the Razor page.
    /// </summary>
    public RateKey? Key =>
        string.IsNullOrWhiteSpace(this.Name) || this.EffectiveDate is null
            ? null
            : new RateKey(this.Name, this.EffectiveDate.Value);

    /// <summary>
    /// Creates a form model from a persisted rate snapshot.
    /// </summary>
    /// <param name="snapshot">The snapshot supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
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
            NeverCancels = rate.NeverCancels,
        };
    }
}
