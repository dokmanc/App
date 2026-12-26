using System.ComponentModel.DataAnnotations;
using App.Application.Rates;
using App.Domain;
using App.Web.Pages.Rates;
using App.Web.Validation;

namespace App.Tests.Rates;

/// <summary>
/// Tests rate form model behavior.
/// </summary>
public class RateFormModelTests
{
    /// <summary>
    /// Verifies that populates original and current values.
    /// </summary>
    [Fact]
    public void FromSnapshot_PopulatesOriginalAndCurrentValues()
    {
        DateOnly effectDate = new(2026, 1, 10);
        DateOnly cancelDate = new(2026, 2, 10);
        Rate rate = new("Alpha", 12.50m, effectDate, cancelDate);
        RateSnapshot snapshot = new(rate, RateVersion.Stamp(new DateTimeOffset(2026, 1, 15, 8, 0, 0, TimeSpan.Zero)));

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

    /// <summary>
    /// Verifies that <c>ToRate</c> trims name and uses sentinel value for never cancels.
    /// </summary>
    [Fact]
    public void ToRate_TrimsNameAndUsesSentinelValueForNeverCancels()
    {
        RateFormModel model = new()
        {
            Name = "  Alpha  ",
            Amount = 12.50m,
            EffectiveDate = new DateOnly(2026, 1, 10),
            CancelDate = null,
        };

        Rate rate = model.ToRate();

        Assert.Equal("Alpha", rate.Name);
        Assert.Equal(12.50m, rate.Amount);
        Assert.Equal(new DateOnly(2026, 1, 10), rate.EffectiveDate);
        Assert.Equal(RateRules.NeverCancels, rate.CancelDate);
    }

    /// <summary>
    /// Verifies that <c>Validate</c> rejects rename and amount precision errors.
    /// </summary>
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
            CancelDate = new DateOnly(2026, 1, 9),
        };

        List<ValidationResult> results = [.. model.Validate(new ValidationContext(model))];

        Assert.Contains(results, result =>
            result.MemberNames.Contains(nameof(RateFormModel.Name)) &&
            result.ErrorMessage == RateRules.NameImmutableMessage);
        Assert.Contains(results, result =>
            result.MemberNames.Contains(nameof(RateFormModel.Amount)) &&
            result.ErrorMessage == "Amount cannot have more than 2 decimal places.");
    }

    /// <summary>
    /// Verifies that <c>DateCompareAttribute</c> rejects cancel date before effective date.
    /// </summary>
    [Fact]
    public void DateCompareAttribute_RejectsCancelDateBeforeEffectiveDate()
    {
        RateFormModel model = new()
        {
            EffectiveDate = new DateOnly(2026, 1, 10),
            CancelDate = new DateOnly(2026, 1, 9),
        };
        DateCompareAttribute attribute = new(
            nameof(RateFormModel.EffectiveDate),
            DateComparison.GreaterThan)
        {
            ErrorMessage = RateRules.CancelAfterEffectiveMessage,
        };

        ValidationResult? result = attribute.GetValidationResult(model.CancelDate, new ValidationContext(model)
        {
            MemberName = nameof(RateFormModel.CancelDate),
        });

        Assert.NotNull(result);
        Assert.Equal(RateRules.CancelAfterEffectiveMessage, result.ErrorMessage);
    }

    /// <summary>
    /// Verifies that <c>RateCancelDateAttribute</c> rejects a cancel date beyond the horizon.
    /// </summary>
    [Fact]
    public void RateCancelDateAttribute_RejectsCancelDateBeyondHorizon()
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        RateFormModel model = new()
        {
            EffectiveDate = today,
            CancelDate = RateRules.MaxCancelDate(today).AddDays(1),
        };
        RateCancelDateAttribute attribute = new();

        ValidationResult? result = attribute.GetValidationResult(model.CancelDate, new ValidationContext(model)
        {
            MemberName = nameof(RateFormModel.CancelDate),
        });

        Assert.NotNull(result);
        Assert.Equal(RateRules.CancelHorizonMessage, result.ErrorMessage);
    }

    /// <summary>
    /// Verifies that from snapshot maps values and key.
    /// </summary>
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

    /// <summary>
    /// Verifies that factory methods expose status and failure values.
    /// </summary>
    [Fact]
    public void RateListResult_FactoryMethods_ExposeStatusAndFailureValues()
    {
        IReadOnlyList<Rate> rates = [new("Alpha", 10m, new DateOnly(2026, 1, 10), new DateOnly(2026, 2, 10))];

        RateListResult fromRates = RateListResult.From(rates);
        RateListResult failed = RateListResult.Failed("Broken");

        Assert.Equal(rates, fromRates.Rates);
        Assert.Null(fromRates.Error);
        Assert.Equal("Broken", failed.Error);
        Assert.Empty(failed.Rates);
    }

    /// <summary>
    /// Verifies that factory methods describe conflict and invalid states.
    /// </summary>
    [Fact]
    public void RateSaveResult_FactoryMethods_DescribeConflictAndInvalidStates()
    {
        RateRuleViolation violation = new(RateFields.Name, "Bad name");

        RateSaveResult invalid = RateSaveResult.Invalid([violation]);
        RateSaveResult conflict = RateSaveResult.Conflict("Someone changed it");
        RateSaveResult missing = RateSaveResult.Missing("It was removed");

        Assert.Equal(RateSaveStatus.Invalid, invalid.Status);
        Assert.Equal([violation], invalid.Violations);
        Assert.False(invalid.IsStale);
        Assert.Equal(RateSaveStatus.Conflict, conflict.Status);
        Assert.True(conflict.IsStale);
        Assert.Equal(RateSaveStatus.Missing, missing.Status);
        Assert.True(missing.IsStale);
        Assert.Equal(RateSaveStatus.Success, RateSaveResult.Success.Status);
        Assert.True(RateSaveResult.Success.Succeeded);
    }
}
