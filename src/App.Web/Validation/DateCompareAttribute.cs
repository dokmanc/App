using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace App.Web.Validation;

/// <summary>
/// Compares a date property with another date property on the same model and
/// emits the matching unobtrusive client rule.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]                                                     // {NOTE} unfiled/ag4TDFbWX8QRGBmRdHBzqM.md {EDIT} {DELETE}
public sealed class
    DateCompareAttribute : ValidationAttribute,
    IClientModelValidator                                                                               // {NOTE} unfiled/oH1bsEPY3CfX5gSVqrRins.md {EDIT} {DELETE}
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DateCompareAttribute"/> class.
    /// </summary>
    /// <param name="comparison">
    /// The <see cref="DateComparison"/> the value must satisfy against
    /// <paramref name="otherProperty"/>.
    /// </param>
    /// <param name="otherProperty">
    /// The other date property to compare with.
    /// </param>
    public DateCompareAttribute(DateComparison comparison, string otherProperty)
    {
        this.Comparison = comparison;
        this.OtherProperty = otherProperty;
    }

    /// <summary>
    /// Gets the other date property used by this comparison.
    /// </summary>
    public string OtherProperty { get; }

    /// <summary>
    /// Gets the <see cref="DateComparison"/> applied to the two dates.
    /// </summary>
    public DateComparison Comparison { get; }

    /// <summary>
    /// Adds unobtrusive validation attributes for the date comparison.
    /// </summary>
    /// <param name="context">
    /// The <see cref="ClientModelValidationContext"/> for the current model property.
    /// </param>
    public void AddValidation(ClientModelValidationContext context)
    {
        // Optional date fields have no other client validation, so this attribute
        // has to opt the field into unobtrusive parsing itself.
        Add(context, "data-val", "true");
        Add(context, Rule, FormatErrorMessage(context.ModelMetadata.GetDisplayName()));
        Add(context, $"{Rule}-other", $"*.{this.OtherProperty}");
        Add(context, $"{Rule}-comparison", ClientComparison(this.Comparison));
    }

    /// <summary>
    /// Validates the date against <see cref="OtherProperty"/> using <see cref="Comparison"/>.
    /// </summary>
    /// <param name="value">
    /// Candidate date supplied by model binding.
    /// </param>
    /// <param name="validationContext">
    /// The <see cref="ValidationContext"/> that provides model metadata.
    /// </param>
    /// <returns>
    /// A validation error when there are two valid dates to compare and the comparison fails; otherwise, <see cref="ValidationResult.Success"/>.
    /// </returns>
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (!TryReadDate(value, out DateOnly date))
        {
            return ValidationResult.Success;
        }

        if (!TryReadDate(ReadOtherDate(validationContext), out DateOnly otherDate))
        {
            return ValidationResult.Success;
        }

        if (Matches(date.CompareTo(otherDate), this.Comparison))
        {
            return ValidationResult.Success;
        }

        string[]? members = validationContext.MemberName is null
            ? null
            : [validationContext.MemberName];

        return new ValidationResult(FormatErrorMessage(validationContext.DisplayName), members);
    }

    private const string Rule = "data-val-datecompare";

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
    private static void
        Add(ClientModelValidationContext context, string key, string value)                                                             // {NOTE} unfiled/mQf37JpzKq5oM2ekc9eFSL.md {EDIT} {DELETE}
    {
        if (!context.Attributes.ContainsKey(key))
        {
            context.Attributes.Add(key, value);
        }
    }

    /// <summary>
    /// Maps <paramref name="comparison"/> to the token the client rule reads.
    /// </summary>
    /// <param name="comparison">
    /// The <see cref="DateComparison"/> to emit.
    /// </param>
    /// <returns>
    /// The client comparison token.
    /// </returns>
    private static string ClientComparison(DateComparison comparison) =>
        comparison switch
        {
            DateComparison.Equal => "eq",
            DateComparison.NotEqual => "neq",
            DateComparison.GreaterThan => "gt",
            DateComparison.GreaterThanOrEqual => "gte",
            DateComparison.LessThan => "lt",
            DateComparison.LessThanOrEqual => "lte",
            _ => throw new InvalidOperationException($"Unknown date comparison '{comparison}'."),
        };

    /// <summary>
    /// Evaluates whether <paramref name="comparison"/> satisfies <paramref name="dateComparison"/>.
    /// </summary>
    /// <param name="comparison">
    /// Result of <see cref="DateOnly.CompareTo(DateOnly)"/>.
    /// </param>
    /// <param name="dateComparison">
    /// The <see cref="DateComparison"/> to apply.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the comparison holds.
    /// </returns>
    private static bool Matches(int comparison, DateComparison dateComparison) =>
        dateComparison switch
        {
            DateComparison.Equal => comparison == 0,
            DateComparison.NotEqual => comparison != 0,
            DateComparison.GreaterThan => comparison > 0,
            DateComparison.GreaterThanOrEqual => comparison >= 0,
            DateComparison.LessThan => comparison < 0,
            DateComparison.LessThanOrEqual => comparison <= 0,
            _ => throw new InvalidOperationException($"Unknown date comparison '{dateComparison}'."),
        };

    /// <summary>
    /// Reads a <see cref="DateOnly"/> from <paramref name="value"/> when one is present.
    /// </summary>
    /// <param name="value">
    /// Bound property value, which may be <see langword="null"/> or a date.
    /// </param>
    /// <param name="date">
    /// The <see cref="DateOnly"/> when <paramref name="value"/> holds one.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when a date was read.
    /// </returns>
    private static bool TryReadDate(object? value, out DateOnly date)
    {
        switch (value)
        {
            case DateOnly dateOnly:
                date = dateOnly;
                return true;
            case DateTime dateTime:
                date = DateOnly.FromDateTime(dateTime);
                return true;
            case DateTimeOffset dateTimeOffset:
                date = DateOnly.FromDateTime(dateTimeOffset.DateTime);
                return true;
            default:
                date = default;
                return false;
        }
    }

    /// <summary>
    /// Reads the date property referenced by <see cref="OtherProperty"/>.
    /// </summary>
    /// <param name="validationContext">
    /// The <see cref="ValidationContext"/> containing the current model instance.
    /// </param>
    /// <returns>
    /// The other property value when the property exists; otherwise, <see langword="null"/>.
    /// </returns>
    private object? ReadOtherDate(ValidationContext validationContext)
    {
        PropertyInfo? property = validationContext.ObjectType.GetProperty(this.OtherProperty);
        return property?.GetValue(validationContext.ObjectInstance);
    }
}
