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

    public RateCancelDateAttribute(string effectiveDateProperty)
    {
        EffectiveDateProperty = effectiveDateProperty;
    }

    public string EffectiveDateProperty { get; }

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

    private DateOnly? ReadEffectiveDate(ValidationContext validationContext)
    {
        PropertyInfo? property = validationContext.ObjectType.GetProperty(EffectiveDateProperty);
        return property?.GetValue(validationContext.ObjectInstance) as DateOnly?;
    }

    private static DateOnly Today(object? timeProvider) =>
        DateOnly.FromDateTime(((timeProvider as TimeProvider) ?? TimeProvider.System).GetLocalNow().Date);

    private static void Add(ClientModelValidationContext context, string key, string value)
    {
        if (!context.Attributes.ContainsKey(key))
        {
            context.Attributes.Add(key, value);
        }
    }
}
