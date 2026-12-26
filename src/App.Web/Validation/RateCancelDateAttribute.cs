using System.ComponentModel.DataAnnotations;
using App.Domain;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace App.Web.Validation;

/// <summary>
/// Applies the cancel-date horizon rules from <see cref="RateRules"/> on the
/// server and emits the boundaries the browser needs so the client check stays
/// generic.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class RateCancelDateAttribute : ValidationAttribute, IClientModelValidator
{
    /// <summary>
    /// Adds unobtrusive validation attributes needed for the client-side cancel-date horizon rule.
    /// </summary>
    /// <param name="context">
    /// The <see cref="ClientModelValidationContext"/> for the current model property.
    /// </param>
    public void AddValidation(ClientModelValidationContext context)
    {
        DateOnly today = Today(context.ActionContext.HttpContext.RequestServices.GetService(typeof(TimeProvider)));

        // The cancel date has no other client validation, so this attribute has
        // to opt the field into unobtrusive parsing itself.
        Add(context, "data-val", "true");
        Add(context, Rule, RateRules.CancelHorizonMessage);
        Add(context, $"{Rule}-max", RateRules.Format(RateRules.MaxCancelDate(today)));
        Add(context, $"{Rule}-sentinel", RateRules.Format(RateRules.NeverCancels));
    }

    /// <summary>
    /// Validates the cancel date against the configured horizon rules.
    /// </summary>
    /// <param name="value">
    /// Candidate cancel date supplied by model binding.
    /// </param>
    /// <param name="validationContext">
    /// The <see cref="ValidationContext"/> that provides model metadata and services.
    /// </param>
    /// <returns>
    /// A validation error when the horizon is exceeded; otherwise, <see cref="ValidationResult.Success"/>.
    /// </returns>
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        // A blank cancel date means the rate never cancels, which is always valid.
        if (value is not DateOnly cancelDate)
        {
            return ValidationResult.Success;
        }

        if (RateRules.IsCancelWithinHorizon(cancelDate, Today(validationContext.GetService(typeof(TimeProvider)))))
        {
            return ValidationResult.Success;
        }

        string[]? members = validationContext.MemberName is null
            ? null
            : [validationContext.MemberName];

        return new ValidationResult(RateRules.CancelHorizonMessage, members);
    }

    private const string Rule = "data-val-ratecancel";

    /// <summary>
    /// Resolves the current local calendar date using the provided <see cref="TimeProvider"/> when available.
    /// </summary>
    /// <param name="timeProvider">
    /// Optional service object expected to be a <see cref="TimeProvider"/>.
    /// </param>
    /// <returns>
    /// The current local date.
    /// </returns>
    private static DateOnly Today(object? timeProvider) =>
        DateOnly.FromDateTime(((timeProvider as TimeProvider) ?? TimeProvider.System).GetLocalNow().Date);

    /// <summary>
    /// Adds a validation attribute only when the key is not already present.
    /// </summary>
    /// <param name="context">
    /// The <see cref="ClientModelValidationContext"/> whose attribute collection is updated.
    /// </param>
    /// <param name="key">
    /// Attribute key to add.
    /// </param>
    /// <param name="value">
    /// Attribute value to assign.
    /// </param>
    private static void Add(ClientModelValidationContext context, string key, string value)
    {
        if (!context.Attributes.ContainsKey(key))
        {
            context.Attributes.Add(key, value);
        }
    }
}
