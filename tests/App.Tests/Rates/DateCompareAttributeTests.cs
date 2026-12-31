using System.ComponentModel.DataAnnotations;
using App.Web.Pages.Rates;
using App.Web.Validation;

namespace App.Tests.Rates;

/// <summary>
/// Tests generic date comparison validation.
/// </summary>
public class DateCompareAttributeTests
{
    /// <summary>
    /// Verifies that <see cref="DateCompareAttribute"/> accepts a later date when
    /// <see cref="DateComparison.GreaterThan"/> is required.
    /// </summary>
    [Fact]
    public void GreaterThan_AcceptsLaterDate()
    {
        RateFormModel model = new()
        {
            EffectiveDate = new DateOnly(2026, 1, 10),
            CancelDate = new DateOnly(2026, 1, 11),
        };

        Assert.Null(Validate(model));
    }

    /// <summary>
    /// Verifies that <see cref="DateCompareAttribute"/> rejects an equal date when
    /// <see cref="DateComparison.GreaterThan"/> is required.
    /// </summary>
    [Fact]
    public void GreaterThan_RejectsEqualDate()
    {
        RateFormModel model = new()
        {
            EffectiveDate = new DateOnly(2026, 1, 10),
            CancelDate = new DateOnly(2026, 1, 10),
        };

        Assert.NotNull(Validate(model));
    }

    /// <summary>
    /// Verifies that <see cref="DateCompareAttribute"/> skips comparison when either
    /// date is blank.
    /// </summary>
    [Fact]
    public void GreaterThan_SkipsBlankDates()
    {
        RateFormModel missingCancel = new()
        {
            EffectiveDate = new DateOnly(2026, 1, 10),
            CancelDate = null,
        };
        RateFormModel missingEffective = new()
        {
            EffectiveDate = null,
            CancelDate = new DateOnly(2026, 1, 10),
        };

        Assert.Null(Validate(missingCancel));
        Assert.Null(Validate(missingEffective));
    }

    /// <summary>
    /// Verifies that <see cref="DateCompareAttribute"/> accepts an equal date when
    /// <see cref="DateComparison.GreaterThanOrEqual"/> is required.
    /// </summary>
    [Fact]
    public void GreaterThanOrEqual_AcceptsEqualDate()
    {
        RateFormModel model = new()
        {
            EffectiveDate = new DateOnly(2026, 1, 10),
            CancelDate = new DateOnly(2026, 1, 10),
        };
        DateCompareAttribute attribute = new(
            DateComparison.GreaterThanOrEqual,
            nameof(RateFormModel.EffectiveDate));

        ValidationResult? result = attribute.GetValidationResult(
            model.CancelDate,
            new ValidationContext(model)
            {
                MemberName = nameof(RateFormModel.CancelDate),
            });

        Assert.Null(result);
    }

    private static ValidationResult? Validate(RateFormModel model)
    {
        DateCompareAttribute attribute = new(
            DateComparison.GreaterThan,
            nameof(RateFormModel.EffectiveDate));

        return attribute.GetValidationResult(
            model.CancelDate,
            new ValidationContext(model)
            {
                MemberName = nameof(RateFormModel.CancelDate),
            });
    }
}
