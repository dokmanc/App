using App.Domain;

namespace App.Tests.Rates;

/// <summary>
/// Tests rate rules behavior.
/// </summary>
public class RateRulesTests
{
    /// <summary>
    /// Verifies that <c>IsSameName</c> uses trimmed ordinal comparison.
    /// </summary>
    [Fact]
    public void IsSameName_UsesTrimmedOrdinalComparison()
    {
        Assert.True(RateRules.IsSameName("Alpha", "Alpha"));
        Assert.True(RateRules.IsSameName("  Alpha  ", "Alpha"));
        Assert.False(RateRules.IsSameName("Alpha", "alpha"));
        Assert.False(RateRules.IsSameName(null, "Alpha"));
    }

    /// <summary>
    /// Verifies that <c>IsEffectiveDateAllowed</c> rejects sentinel value.
    /// </summary>
    [Fact]
    public void IsEffectiveDateAllowed_RejectsSentinelValue()
    {
        Assert.True(RateRules.IsEffectiveDateAllowed(new DateOnly(2026, 1, 10)));
        Assert.False(RateRules.IsEffectiveDateAllowed(RateRules.NeverCancels));
    }

    /// <summary>
    /// Verifies that <c>IsCancelWithinHorizon</c> allows never cancels and restricts future date.
    /// </summary>
    [Fact]
    public void IsCancelWithinHorizon_AllowsNeverCancelsAndRestrictsFutureDate()
    {
        DateOnly today = new(2026, 1, 1);

        Assert.True(RateRules.IsCancelWithinHorizon(RateRules.NeverCancels, today));
        Assert.True(RateRules.IsCancelWithinHorizon(today.AddYears(20), today));
        Assert.False(RateRules.IsCancelWithinHorizon(today.AddYears(20).AddDays(1), today));
    }

    /// <summary>
    /// Verifies that <c>Validate</c> reports effective date and order violations.
    /// </summary>
    [Fact]
    public void Validate_ReportsEffectiveDateAndOrderViolations()
    {
        DateOnly today = new(2026, 1, 1);

        IReadOnlyList<RateRuleViolation> violations = RateRules.Validate(
            RateRules.NeverCancels,
            new DateOnly(2026, 1, 1),
            today);

        Assert.Contains(violations, v =>
            v.Field == RateFields.EffectiveDate &&
            v.Message == RateRules.EffectiveDateMessage);
        Assert.Contains(violations, v =>
            v.Field == RateFields.CancelDate &&
            v.Message == RateRules.CancelAfterEffectiveMessage);
        Assert.DoesNotContain(violations, v => v.Message == RateRules.CancelHorizonMessage);
    }

    /// <summary>
    /// Verifies that <c>MaxCancelDate</c> uses twenty year window and iso formatting.
    /// </summary>
    [Fact]
    public void MaxCancelDate_UsesTwentyYearWindowAndIsoFormatting()
    {
        DateOnly today = new(2026, 1, 1);

        Assert.Equal(today.AddYears(20), RateRules.MaxCancelDate(today));
        Assert.Equal("2026-01-01", RateRules.Format(new DateOnly(2026, 1, 1)));
        Assert.Equal("9999-12-31", RateRules.Format(RateRules.NeverCancels));
    }
}
