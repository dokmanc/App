using System.ComponentModel.DataAnnotations;
using RazorApp.Domain;
using RazorApp.Web.Validation;

namespace RazorApp.Web.Pages.Rates;

/// <summary>
/// Create and edit form for a rate. Hosted by the modal on the list page and by
/// the standalone Edit page through the shared _RateForm partial.
/// </summary>
public sealed class RateFormModel : IValidatableObject
{
    // RATE_AMT is DECIMAL(19, 2), leaving 17 digits ahead of the decimal point.
    private const string MinAmount = "-99999999999999999.99";
    private const string MaxAmount = "99999999999999999.99";

    /// <summary>Key of the row being edited. Empty for a new rate.</summary>
    public string? OriginalName { get; set; }

    public DateOnly? OriginalEffectiveDate { get; set; }

    /// <summary>
    /// Version the row carried when this form loaded, posted back so the save
    /// can be refused if the row has moved on since.
    /// </summary>
    public string? Version { get; set; }

    /// <summary>Another session saved the row, so the save was refused.</summary>
    public bool Conflict { get; set; }

    /// <summary>The row is gone, so there is nothing left to save.</summary>
    public bool Missing { get; set; }

    /// <summary>Message for the stale alert, supplied by the service.</summary>
    public string? StaleMessage { get; set; }

    /// <summary>Where the alert's reload link points.</summary>
    public string? ReloadUrl { get; set; }

    public RateVersion LoadedVersion => RateVersion.Parse(Version);

    [Required]
    [StringLength(100)]
    [Display(Name = "Rate name")]
    public string? Name { get; set; }

    [Required]
    [Display(Name = "Amount")]
    [Range(typeof(decimal), MinAmount, MaxAmount,
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true,
        ErrorMessage = "Amount must be between {1} and {2}.")]
    public decimal? Amount { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Effective date")]
    public DateOnly? EffectiveDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Cancel date")]
    [RateCancelDate(nameof(EffectiveDate))]
    public DateOnly? CancelDate { get; set; }

    public bool IsEdit => OriginalKey is not null;

    public RateKey? OriginalKey =>
        string.IsNullOrWhiteSpace(OriginalName) || OriginalEffectiveDate is null
            ? null
            : new RateKey(OriginalName, OriginalEffectiveDate.Value);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EffectiveDate is { } effectiveDate && !RateRules.IsEffectiveDateAllowed(effectiveDate))
        {
            yield return new ValidationResult(
                RateRules.EffectiveDateMessage,
                [nameof(EffectiveDate)]);
        }

        if (Amount is { } amount && decimal.Round(amount, 2) != amount)
        {
            yield return new ValidationResult(
                "Amount cannot have more than 2 decimal places.",
                [nameof(Amount)]);
        }

        // Read-only inputs still post their value, so the rename is refused here.
        if (IsEdit && !RateRules.IsSameName(OriginalName, Name))
        {
            yield return new ValidationResult(
                RateRules.NameImmutableMessage,
                [nameof(Name)]);
        }
    }

    /// <summary>A blank cancel date is stored as the never-cancels sentinel.</summary>
    public Rate ToRate() => new(
        Name?.Trim() ?? string.Empty,
        Amount ?? 0m,
        EffectiveDate ?? default,
        CancelDate ?? RateRules.NeverCancels);

    public static RateFormModel FromSnapshot(RateSnapshot snapshot)
    {
        var rate = snapshot.Rate;

        return new RateFormModel
        {
            OriginalName = rate.Name,
            OriginalEffectiveDate = rate.EffectiveDate,
            Version = snapshot.Version.ToToken(),
            Name = rate.Name,
            Amount = rate.Amount,
            EffectiveDate = rate.EffectiveDate,
            CancelDate = rate.NeverCancels ? null : rate.CancelDate
        };
    }
}
