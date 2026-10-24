using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using App.Domain;
using System.Reflection;

namespace App.Web.Validation;

/// <summary>
/// Applies the cancel-date rules from <see cref="RateRules"/> on the server and
/// emits the boundaries the browser needs so the client check stays generic.
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class RateCancelDateAttribute : ValidationAttribute, IClientModelValidator
{
    private const string Rule = "data-val-ratecancel";

    /// <summary>
    /// Initializes a new instance of the <see cref="RateCancelDateAttribute"/> class.
    /// </summary>
    public RateCancelDateAttribute(string effectiveDateProperty)
    {
        EffectiveDateProperty = effectiveDateProperty;
    }

    /// <summary>
    /// Gets the effectivedateproperty produced by this ratecanceldateattribute.
    /// </summary>
    public string EffectiveDateProperty { get; }

    /// <summary>
    /// Determines whether valid.
    /// </summary>
    /// <param name="value">The value value.</param>
    /// <param name="validationContext">The validation context value.</param>
    /// <returns>The operation result.</returns>
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        // A blank cancel date means the rate never cancels, which is always valid.
        if (value is not DateOnly cancelDate)
        {
            return ValidationResult.Success;
        }

        string[]? members = validationContext.MemberName is null
            ? null
            : new[] { validationContext.MemberName };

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

    /// <summary>
    /// Adds validation.
    /// </summary>
    /// <param name="context">The context value.</param>
    public void AddValidation(ClientModelValidationContext context)
    {
        DateOnly today = Today(context.ActionContext.HttpContext.RequestServices.GetService(typeof(TimeProvider)));

        // The cancel date has no other client validation, so this attribute has
        // to opt the field into unobtrusive parsing itself.
        Add(context, "data-val", "true");
        Add(context, Rule, RateRules.CancelAfterEffectiveMessage);
        Add(context, $"{Rule}-other", $"*.{EffectiveDateProperty}");
        Add(context, $"{Rule}-max", RateRules.Format(RateRules.MaxCancelDate(today)));
        Add(context, $"{Rule}-sentinel", RateRules.Format(RateRules.NeverCancels));
        Add(context, $"{Rule}-aftermessage", RateRules.CancelAfterEffectiveMessage);
        Add(context, $"{Rule}-maxmessage", RateRules.CancelHorizonMessage);
    }

    /// <summary>
    /// Reads effective date.
    /// </summary>
    /// <param name="validationContext">The validation context value.</param>
    /// <returns>The operation result.</returns>
    private DateOnly? ReadEffectiveDate(ValidationContext validationContext)
    {
        PropertyInfo? property = validationContext.ObjectType.GetProperty(EffectiveDateProperty);
        return property?.GetValue(validationContext.ObjectInstance) as DateOnly?;
    }

    /// <summary>
    /// Converts the current value into d ay.
    /// </summary>
    /// <param name="time provider">The time provider value.</param>
    /// <returns>The computed result.</returns>
    private static DateOnly Today(object? timeProvider) =>
        DateOnly.FromDateTime(((timeProvider as TimeProvider) ?? TimeProvider.System).GetLocalNow().Date);

    /// <summary>
    /// Executes add.
    /// </summary>
    /// <param name="context">The context value.</param>
    /// <param name="key">The key value.</param>
    /// <param name="value">The value value.</param>
    private static void Add(ClientModelValidationContext context, string key, string value)
    {
        if (!context.Attributes.ContainsKey(key))
        {
            context.Attributes.Add(key, value);
        }
    }
}
