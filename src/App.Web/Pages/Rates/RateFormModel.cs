using System.ComponentModel.DataAnnotations;
using App.Domain;
using App.Web.Validation;

namespace App.Web.Pages.Rates;

/// <summary>
/// Create and edit form for a rate. Hosted by the modal on the list page and by
/// the standalone Edit page through the shared _RateForm partial.
/// </summary>
public sealed class RateFormModel : IValidatableObject
{
    /// <summary>Gets or sets key of the row being edited. Empty for a new rate.</summary>
    public string? OriginalName { get; set; }

    /// <summary>
    /// Gets or sets the original effective date used for page input and rendering state.
    /// </summary>
    public DateOnly? OriginalEffectiveDate { get; set; }

    /// <summary>
    /// Gets or sets version the row carried when this form loaded, posted back so the save
    /// can be refused if the row has moved on since.
    /// </summary>
    public string? Version { get; set; }

    /// <summary>Gets or sets a value indicating whether another session saved the row, so the save was refused.</summary>
    public bool Conflict { get; set; }

    /// <summary>Gets or sets a value indicating whether the row is gone, so there is nothing left to save.</summary>
    public bool Missing { get; set; }

    /// <summary>Gets or sets message for the stale alert, supplied by the service.</summary>
    public string? StaleMessage { get; set; }

    /// <summary>Gets or sets where the alert's reload link points.</summary>
    public string? ReloadUrl { get; set; }

    /// <summary>
    /// Gets the loaded version exposed to the Razor page.
    /// </summary>
    public RateVersion LoadedVersion => RateVersion.Parse(this.Version);

    /// <summary>
    /// Gets or sets the name used for page input and rendering state.
    /// </summary>
    [Required]
    [StringLength(100)]
    [Display(Name = "Rate name")]
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets the amount used for page input and rendering state.
    /// </summary>
    [Required]
    [Display(Name = "Amount")]
    [Range(
        typeof(decimal),
        MinAmount,
        MaxAmount,
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true,
        ErrorMessage = "Amount must be between {1} and {2}."
        )
    ]
    public decimal? Amount { get; set; }

    /// <summary>
    /// Gets or sets the effective date used for page input and rendering state.
    /// </summary>
    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Effective date")]
    public DateOnly? EffectiveDate { get; set; }

    /// <summary>
    /// Gets or sets the cancel date used for page input and rendering state.
    /// </summary>
    [DataType(DataType.Date)]
    [Display(Name = "Cancel date")]
    [DateCompare(
        nameof(EffectiveDate),
        DateComparison.GreaterThan,
        ErrorMessage = RateRules.CancelAfterEffectiveMessage)]
    [RateCancelDate]
    public DateOnly? CancelDate { get; set; }

    /// <summary>
    /// Gets a value indicating whether edit.
    /// </summary>
    public bool IsEdit => this.OriginalKey is not null;

    /// <summary>
    /// Gets the original key exposed to the Razor page.
    /// </summary>
    public RateKey? OriginalKey =>
        string.IsNullOrWhiteSpace(this.OriginalName) || this.OriginalEffectiveDate is null
            ? null
            : new RateKey(this.OriginalName, this.OriginalEffectiveDate.Value);

    /// <summary>
    /// Creates a form model from a persisted rate snapshot.
    /// </summary>
    /// <param name="snapshot">The snapshot supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
    public static RateFormModel FromSnapshot(RateSnapshot snapshot)
    {
        Rate rate = snapshot.Rate;

        return new RateFormModel
        {
            OriginalName = rate.Name,
            OriginalEffectiveDate = rate.EffectiveDate,
            Version = snapshot.Version.ToToken(),
            Name = rate.Name,
            Amount = rate.Amount,
            EffectiveDate = rate.EffectiveDate,
            CancelDate = rate.NeverCancels ? null : rate.CancelDate,
        };
    }

    /// <summary>
    /// Validates input and returns any business-rule violations.
    /// </summary>
    /// <returns>The result of validate.</returns>
    /// <param name="validationContext">The validation context supplied to the operation.</param>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (this.EffectiveDate is { } effectiveDate && !RateRules.IsEffectiveDateAllowed(effectiveDate))
        {
            yield return new ValidationResult(
                RateRules.EffectiveDateMessage,
                [nameof(this.EffectiveDate)]);
        }

        if (this.Amount is { } amount && decimal.Round(amount, 2) != amount)
        {
            yield return new ValidationResult(
                "Amount cannot have more than 2 decimal places.",
                [nameof(this.Amount)]);
        }

        // Read-only inputs still post their value, so the rename is refused here.
        if (this.IsEdit && !RateRules.IsSameName(this.OriginalName, this.Name))
        {
            yield return new ValidationResult(
                RateRules.NameImmutableMessage,
                [nameof(this.Name)]);
        }
    }

    /// <summary>A blank cancel date is stored as the never-cancels sentinel.</summary>
    /// <returns>The result of to rate.</returns>
    public Rate ToRate() => new(
        this.Name?.Trim() ?? string.Empty,
        this.Amount ?? 0m,
        this.EffectiveDate ?? default,
        this.CancelDate ?? RateRules.NeverCancels);

    // RATE_AMT is DECIMAL(19, 2), leaving 17 digits ahead of the decimal point.
    private const string MinAmount = "-99999999999999999.99";

    private const string MaxAmount = "99999999999999999.99";
}
