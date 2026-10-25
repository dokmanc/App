using System.ComponentModel.DataAnnotations;
using App.Application.Rates;
using App.Domain;
using App.Web.Pages.Rates;
using App.Web.Validation;

namespace App.Tests.Rates;

public class RateFormModelTests
{
    [Fact]
    public void FromSnapshot_PopulatesOriginalAndCurrentValues()
    {
        DateOnly effectDate = new(2026, 1, 10);
        DateOnly cancelDate = new(2026, 2, 10);
        Rate rate = new("Alpha", 12.50m, effectDate, cancelDate);
        RateSnapshot snapshot = new RateSnapshot(rate, RateVersion.Stamp(new DateTimeOffset(2026, 1, 15, 8, 0, 0, TimeSpan.Zero)));

        RateFormModel model = RateFormModel.FromSnapshot(snapshot);

        Assert.Equal(rate.Name, model.OriginalName);
        Assert.Equal(effectDate, model.OriginalEffectiveDate);
        Assert.Equal(snapshot.Version.ToToken(), model.Version);
        Assert.Equal(rate.Name, model.Name);
        Assert.Equal(rate.Amount, model.Amount);
        Assert.Equal(effectDate, model.EffectiveDate);
        Assert.Equal(cancelDate, model.CancelDate);
        Assert.Equal(snapshot.Version, model.LoadedVersion);
    }

    [Fact]
    public void ToRate_TrimsNameAndUsesSentinelValueForNeverCancels()
    {
        RateFormModel model = new()
        {
            Name = "  Alpha  ",
            Amount = 12.50m,
            EffectiveDate = new DateOnly(2026, 1, 10),
            CancelDate = null
        };

        Rate rate = model.ToRate();

        Assert.Equal("Alpha", rate.Name);
        Assert.Equal(12.50m, rate.Amount);
        Assert.Equal(new DateOnly(2026, 1, 10), rate.EffectiveDate);
        Assert.Equal(RateRules.NeverCancels, rate.CancelDate);
    }

    [Fact]
    public void Validate_RejectsRenameAndAmountPrecisionErrors()
    {
        DateOnly effectiveDate = new(2026, 1, 10);
        RateFormModel model = new()
        {
            OriginalName = "Alpha",
            OriginalEffectiveDate = effectiveDate,
            Name = "Beta",
            Amount = 12.345m,
            EffectiveDate = effectiveDate,
            CancelDate = new DateOnly(2026, 1, 9)
        };

        List<ValidationResult> results = model.Validate(new ValidationContext(model)).ToList();

        Assert.Contains(results, result =>
            result.MemberNames.Contains(nameof(RateFormModel.Name)) &&
            result.ErrorMessage == RateRules.NameImmutableMessage);
        Assert.Contains(results, result =>
            result.MemberNames.Contains(nameof(RateFormModel.Amount)) &&
            result.ErrorMessage == "Amount cannot have more than 2 decimal places.");
    }

    [Fact]
    public void RateCancelDateAttribute_RejectsCancelDateBeforeEffectiveDate()
    {
        RateFormModel model = new()
        {
            EffectiveDate = new DateOnly(2026, 1, 10),
            CancelDate = new DateOnly(2026, 1, 9)
        };
        RateCancelDateAttribute attribute = new(nameof(RateFormModel.EffectiveDate));

        ValidationResult? result = attribute.GetValidationResult(model.CancelDate, new ValidationContext(model)
        {
            MemberName = nameof(RateFormModel.CancelDate)
        });

        Assert.NotNull(result);
        Assert.Equal(RateRules.CancelAfterEffectiveMessage, result!.ErrorMessage);
    }

    [Fact]
    public void RateDeleteFormModel_FromSnapshot_MapsValuesAndKey()
    {
        DateOnly effectiveDate = new(2026, 1, 10);
        Rate rate = new("Alpha", 42.75m, effectiveDate, RateRules.NeverCancels);
        RateSnapshot snapshot = new(rate, RateVersion.Stamp(new DateTimeOffset(2026, 1, 12, 13, 0, 0, TimeSpan.Zero)));

        RateDeleteFormModel model = RateDeleteFormModel.FromSnapshot(snapshot);

        Assert.Equal(rate.Name, model.Name);
        Assert.Equal(effectiveDate, model.EffectiveDate);
        Assert.Equal(rate.Amount, model.Amount);
        Assert.Null(model.CancelDate);
        Assert.True(model.NeverCancels);
        Assert.Equal(snapshot.Version.ToToken(), model.Version);
        Assert.Equal(snapshot.Version, model.LoadedVersion);
        Assert.NotNull(model.Key);
        Assert.Equal(rate.Key, model.Key);
    }

    [Fact]
    public void RateListResult_FactoryMethods_ExposeStatusAndFailureValues()
    {
        RatePage page = new([new Rate("Alpha", 10m, new DateOnly(2026, 1, 10), new DateOnly(2026, 2, 10))], 1);

        RateListResult fromPage = RateListResult.From(page);
        RateListResult failed = RateListResult.Failed("Broken");

        Assert.Equal(page.Rates, fromPage.Rates);
        Assert.Equal(page.UnkeyedRows, fromPage.UnkeyedRows);
        Assert.Null(fromPage.Error);
        Assert.Equal("Broken", failed.Error);
        Assert.Empty(failed.Rates);
        Assert.Equal(0, failed.UnkeyedRows);
    }

    [Fact]
    public void RateSaveResult_FactoryMethods_DescribeConflictAndInvalidStates()
    {
        RateRuleViolation violation = new(RateFields.Name, "Bad name");

        RateSaveResult invalid = RateSaveResult.Invalid([violation]);
        RateSaveResult conflict = RateSaveResult.Conflict("Someone changed it");
        RateSaveResult missing = RateSaveResult.Missing("It was removed");

        Assert.Equal(RateSaveStatus.Invalid, invalid.Status);
        Assert.Equal([violation], invalid.Violations);
        Assert.True(invalid.IsStale is false);
        Assert.Equal(RateSaveStatus.Conflict, conflict.Status);
        Assert.True(conflict.IsStale);
        Assert.Equal(RateSaveStatus.Missing, missing.Status);
        Assert.True(missing.IsStale);
        Assert.Equal(RateSaveStatus.Success, RateSaveResult.Success.Status);
        Assert.True(RateSaveResult.Success.Succeeded);
    }
}
