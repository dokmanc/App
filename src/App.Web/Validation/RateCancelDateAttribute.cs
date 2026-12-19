using System.ComponentModel.DataAnnotations;
using System.Reflection;
using App.Domain;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace App.Web.Validation;

/// <summary>
/// Applies the cancel-date rules from <see cref="RateRules"/> on the server and
/// emits the boundaries the browser needs so the client check stays generic.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class RateCancelDateAttribute : ValidationAttribute, IClientModelValidator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RateCancelDateAttribute"/> class.
    /// </summary>
    /// <param name="effectiveDateProperty">The effective date property supplied to the operation.</param>
    public RateCancelDateAttribute(string effectiveDateProperty)
    {
        this.EffectiveDateProperty = effectiveDateProperty;
    }

    /// <summary>
    /// Gets the effective date property used by this component.
    /// </summary>
    public string EffectiveDateProperty { get; }

    /// <summary>
    /// Adds unobtrusive validation attributes needed for the client-side cancel-date rule.
    /// </summary>
    /// <param name="context">Client validation context for the current model property.</param>
    public void AddValidation(ClientModelValidationContext context)
    {
        DateOnly today = Today(context.ActionContext.HttpContext.RequestServices.GetService(typeof(TimeProvider)));

        // The cancel date has no other client validation, so this attribute has
        // to opt the field into unobtrusive parsing itself.
        Add(context, "data-val", "true");
        Add(context, Rule, RateRules.CancelAfterEffectiveMessage);
        Add(context, $"{Rule}-other", $"*.{this.EffectiveDateProperty}");
        Add(context, $"{Rule}-max", RateRules.Format(RateRules.MaxCancelDate(today)));
        Add(context, $"{Rule}-sentinel", RateRules.Format(RateRules.NeverCancels));
        Add(context, $"{Rule}-aftermessage", RateRules.CancelAfterEffectiveMessage);
        Add(context, $"{Rule}-maxmessage", RateRules.CancelHorizonMessage);
    }

    /// <summary>
    /// Validates the cancel date against effective-date ordering and configured horizon rules.
    /// </summary>
    /// <param name="value">Candidate cancel date supplied by model binding.</param>
    /// <param name="validationContext">Validation context that provides model metadata and services.</param>
    /// <returns>A validation error when rules are violated; otherwise, <see cref="ValidationResult.Success"/>.</returns>
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        // A blank cancel date means the rate never cancels, which is always valid.
        if (value is not DateOnly cancelDate)
        {
            return ValidationResult.Success;
        }

        string[]? members = validationContext.MemberName is null
            ? null
            : [validationContext.MemberName];

        DateOnly? effectiveDate = ReadEffectiveDate(validationContext);

        if (effectiveDate is { } effective &&
            !RateRules.IsCancelAfterEffective(effective, cancelDate))
        {
            return new ValidationResult(RateRules.CancelAfterEffectiveMessage, members);
        }

        if (!RateRules.IsCancelWithinHorizon(cancelDate, Today(validationContext.GetService(typeof(TimeProvider)))))
        {
            return new ValidationResult(RateRules.CancelHorizonMessage, members);
        }

        return ValidationResult.Success;
    }

    private const string Rule = "data-val-ratecancel";

    /// <summary>
    /// Resolves the current local calendar date using the provided <see cref="TimeProvider"/> when available.
    /// </summary>
    /// <param name="timeProvider">Optional service object expected to be a <see cref="TimeProvider"/>.</param>
    /// <returns>The current local date.</returns>
    private static DateOnly Today(object? timeProvider) =>
        DateOnly.FromDateTime(((timeProvider as TimeProvider) ?? TimeProvider.System).GetLocalNow().Date);

    /// <summary>
    /// Adds a validation attribute only when the key is not already present.
    /// </summary>
    /// <param name="context">Validation context whose attribute collection is updated.</param>
    /// <param name="key">Attribute key to add.</param>
    /// <param name="value">Attribute value to assign.</param>
    private static void Add(ClientModelValidationContext context, string key, string value)
    {
        if (!context.Attributes.ContainsKey(key))
        {
            context.Attributes.Add(key, value);
        }
    }

    /// <summary>
    /// Reads the effective date property referenced by <see cref="EffectiveDateProperty"/>.
    /// </summary>
    /// <param name="validationContext">Validation context containing the current model instance.</param>
    /// <returns>The effective date when available; otherwise, <see langword="null"/>.</returns>
    private DateOnly? ReadEffectiveDate(ValidationContext validationContext)
    {
        PropertyInfo? property = validationContext.ObjectType.GetProperty(this.EffectiveDateProperty);
        return property?.GetValue(validationContext.ObjectInstance) as DateOnly?;
    }
}
