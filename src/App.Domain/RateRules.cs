using System.Globalization;

namespace App.Domain;

/// <summary>
/// The single source of truth for rate business rules. Server validation, the
/// application service and the client-side boundaries all read from here.
/// </summary>
public static class RateRules
{
    /// <summary>
    /// The max cancel years in future.
    /// </summary>
    public const int MaxCancelYearsInFuture = 20;

    /// <summary>Sentinel cancel date meaning the rate never cancels.</summary>
    public static readonly DateOnly NeverCancels = new(9999, 12, 31);

    /// <summary>
    /// Gets the be.
    /// </summary>
    public static readonly string EffectiveDateMessage =
        $"Effective date cannot be {Format(NeverCancels)}.";

    /// <summary>
    /// The cancel after effective message.
    /// </summary>
    public static readonly string CancelAfterEffectiveMessage =
        "Cancel date must be after the effective date.";

    /// <summary>
    /// Gets the than.
    /// </summary>
    public static readonly string CancelHorizonMessage =
        $"Cancel date cannot be more than {MaxCancelYearsInFuture} years in the future. " +
        $"Leave it blank (stored as {Format(NeverCancels)}) for a rate that never cancels.";

    /// <summary>
    /// The name immutable message.
    /// </summary>
    public static readonly string NameImmutableMessage =
        "Rate name cannot be changed. Create a new rate to use a different name.";

    /// <summary>
    /// The name identifies a rate to the rest of the business, so an existing
    /// rate keeps it for life. Case differences count as a rename.
    /// </summary>
    /// <returns>Whether the condition is satisfied.</returns>
    /// <param name="left">The left supplied to the operation.</param>
    /// <param name="right">The right supplied to the operation.</param>
    public static bool IsSameName(string? left, string? right) =>
        string.Equals(left?.Trim(), right?.Trim(), StringComparison.Ordinal);

    /// <summary>
    /// Evaluates whether never cancels.
    /// </summary>
    /// <param name="cancelDate">Date on which the rate ends, or the never-cancels sentinel.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static bool IsNeverCancels(DateOnly cancelDate) => cancelDate == NeverCancels;

    /// <summary>
    /// Computes the latest allowed cancel date based on configured horizon rules.
    /// </summary>
    /// <param name="today">The today supplied to the operation.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static DateOnly MaxCancelDate(DateOnly today) => today.AddYears(MaxCancelYearsInFuture);

    /// <summary>
    /// Evaluates whether effective date allowed.
    /// </summary>
    /// <param name="effectiveDate">Date on which the rate takes effect.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static bool IsEffectiveDateAllowed(DateOnly effectiveDate) =>
        !IsNeverCancels(effectiveDate);

    /// <summary>
    /// Evaluates whether cancel after effective.
    /// </summary>
    /// <param name="effectiveDate">Date on which the rate takes effect.</param>
    /// <param name="cancelDate">Date on which the rate ends, or the never-cancels sentinel.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static bool IsCancelAfterEffective(DateOnly effectiveDate, DateOnly cancelDate) =>
        cancelDate > effectiveDate;

    /// <summary>
    /// Evaluates whether cancel within horizon.
    /// </summary>
    /// <param name="cancelDate">Date on which the rate ends, or the never-cancels sentinel.</param>
    /// <param name="today">The today supplied to the operation.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static bool IsCancelWithinHorizon(DateOnly cancelDate, DateOnly today) =>
        IsNeverCancels(cancelDate) || cancelDate <= MaxCancelDate(today);

    /// <summary>
    /// Validates input and returns any business-rule violations.
    /// </summary>
    /// <returns>The result of validate.</returns>
    /// <param name="effectiveDate">Date on which the rate takes effect.</param>
    /// <param name="cancelDate">Date on which the rate is canceled.</param>
    /// <param name="today">Current date used for validation.</param>
    public static IReadOnlyList<RateRuleViolation> Validate(
        DateOnly effectiveDate,
        DateOnly cancelDate,
        DateOnly today)
    {
        List<RateRuleViolation> violations = [];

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

    /// <summary>
    /// Formats the input value for display output.
    /// </summary>
    /// <param name="date">The date supplied to the operation.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static string Format(DateOnly date) =>
        date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
