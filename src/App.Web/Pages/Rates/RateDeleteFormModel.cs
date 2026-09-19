using RazorApp.Domain;

namespace RazorApp.Web.Pages.Rates;

/// <summary>
/// Confirmation state for deleting a rate. Built from a fresh read so the
/// dialog shows current values and posts the version they were read at.
/// </summary>
public sealed class RateDeleteFormModel
{
    public string? Name { get; set; }

    public DateOnly? EffectiveDate { get; set; }

    /// <summary>Version the confirmation was built from.</summary>
    public string? Version { get; set; }

    public decimal? Amount { get; set; }

    public DateOnly? CancelDate { get; set; }

    public bool NeverCancels { get; set; }

    /// <summary>Another session changed the row, so it was left alone.</summary>
    public bool Conflict { get; set; }

    /// <summary>The row is gone, so there is nothing left to confirm.</summary>
    public bool Missing { get; set; }

    public string? StaleMessage { get; set; }

    /// <summary>Where the alert's reload link points without scripting.</summary>
    public string? ReloadUrl { get; set; }

    public RateVersion LoadedVersion => RateVersion.Parse(Version);

    public RateKey? Key =>
        string.IsNullOrWhiteSpace(Name) || EffectiveDate is null
            ? null
            : new RateKey(Name, EffectiveDate.Value);

    public static RateDeleteFormModel FromSnapshot(RateSnapshot snapshot)
    {
        var rate = snapshot.Rate;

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
