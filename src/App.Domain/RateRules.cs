using System.Globalization;

namespace App.Domain;

/// <summary>
/// The single source of truth for rate business rules. Server validation, the
/// application service and the client-side boundaries all read from here.
/// </summary>
public static class RateRules
{
    public const int MaxCancelYearsInFuture = 20;

    /// <summary>Sentinel cancel date meaning the rate never cancels.</summary>
    public static readonly DateOnly NeverCancels = new(9999, 12, 31);

    public static readonly string EffectiveDateMessage =
        $"Effective date cannot be {Format(NeverCancels)}.";

    public static readonly string CancelAfterEffectiveMessage =
        "Cancel date must be after the effective date.";

    public static readonly string CancelHorizonMessage =
        $"Cancel date cannot be more than {MaxCancelYearsInFuture} years in the future. " +
        $"Leave it blank (stored as {Format(NeverCancels)}) for a rate that never cancels.";

    public static readonly string NameImmutableMessage =
        "Rate name cannot be changed. Create a new rate to use a different name.";

    /// <summary>
    /// The name identifies a rate to the rest of the business, so an existing
    /// rate keeps it for life. Case differences count as a rename.
    /// </summary>
    public static bool IsSameName(string? left, string? right) =>
        string.Equals(left?.Trim(), right?.Trim(), StringComparison.Ordinal);

    public static bool IsNeverCancels(DateOnly cancelDate) => cancelDate == NeverCancels;

    public static DateOnly MaxCancelDate(DateOnly today) => today.AddYears(MaxCancelYearsInFuture);

    public static bool IsEffectiveDateAllowed(DateOnly effectiveDate) =>
        !IsNeverCancels(effectiveDate);

    public static bool IsCancelAfterEffective(DateOnly effectiveDate, DateOnly cancelDate) =>
        cancelDate > effectiveDate;

    public static bool IsCancelWithinHorizon(DateOnly cancelDate, DateOnly today) =>
        IsNeverCancels(cancelDate) || cancelDate <= MaxCancelDate(today);

    public static IReadOnlyList<RateRuleViolation> Validate(
        DateOnly effectiveDate,
        DateOnly cancelDate,
        DateOnly today)
    {
        List<RateRuleViolation> violations = new List<RateRuleViolation>();

        if (!IsEffectiveDateAllowed(effectiveDate))
        {
            violations.Add(new RateRuleViolation(RateFields.EffectiveDate, EffectiveDateMessage));
        }

        if (!IsCancelAfterEffective(effectiveDate, cancelDate))
        {
            violations.Add(new RateRuleViolation(RateFields.CancelDate, CancelAfterEffectiveMessage));
        }

        if (!IsCancelWithinHorizon(cancelDate, today))
        {
            violations.Add(new RateRuleViolation(RateFields.CancelDate, CancelHorizonMessage));
        }

        return violations;
    }

    public static string Format(DateOnly date) =>
        date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}

public sealed record RateRuleViolation(string Field, string Message);

/// <summary>
/// Field names shared by rule violations and the web form so violations map
/// straight onto ModelState entries.
/// </summary>
public static class RateFields
{
    public const string Name = nameof(Rate.Name);
    public const string Amount = nameof(Rate.Amount);
    public const string EffectiveDate = nameof(Rate.EffectiveDate);
    public const string CancelDate = nameof(Rate.CancelDate);
}
