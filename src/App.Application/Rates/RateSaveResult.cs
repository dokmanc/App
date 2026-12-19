using App.Domain;

namespace App.Application.Rates;

/// <summary>
/// Represents a rate save result.
/// </summary>
public sealed record RateSaveResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RateSaveResult"/> class.
    /// </summary>
    private RateSaveResult(
        RateSaveStatus status,
        IReadOnlyList<RateRuleViolation> violations,
        string? error)
    {
        this.Status = status;
        this.Violations = violations;
        this.Error = error;
    }

    /// <summary>
    /// Gets the success used by this component.
    /// </summary>
    public static RateSaveResult Success { get; } = new(RateSaveStatus.Success, [], null);

    /// <summary>
    /// Gets the status used by this component.
    /// </summary>
    public RateSaveStatus Status { get; }

    /// <summary>
    /// Gets a value indicating whether the save succeeded.
    /// </summary>
    public bool Succeeded => this.Status == RateSaveStatus.Success;

    /// <summary>Gets a value indicating whether true when the row moved on and the form should offer a reload.</summary>
    public bool IsStale => this.Status is RateSaveStatus.Conflict or RateSaveStatus.Missing;

    /// <summary>Gets rule or uniqueness failures that belong to a specific field.</summary>
    public IReadOnlyList<RateRuleViolation> Violations { get; }

    /// <summary>Gets failure that is not tied to a field, such as a database error.</summary>
    public string? Error { get; }

    /// <summary>
    /// Creates an invalid result containing field-level validation failures.
    /// </summary>
    /// <param name="violations">The violations supplied to the operation.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static RateSaveResult Invalid(IReadOnlyList<RateRuleViolation> violations) =>
        new(RateSaveStatus.Invalid, violations, null);

    /// <summary>
    /// Creates an invalid result containing field-level validation failures.
    /// </summary>
    /// <param name="field">The field supplied to the operation.</param>
    /// <param name="message">The message supplied to the operation.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static RateSaveResult Invalid(string field, string message) =>
        new(RateSaveStatus.Invalid, [new RateRuleViolation(field, message)], null);

    /// <summary>
    /// Creates a conflict result representing optimistic-concurrency failure.
    /// </summary>
    /// <param name="error">The error supplied to the operation.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static RateSaveResult Conflict(string error) =>
        new(RateSaveStatus.Conflict, [], error);

    /// <summary>
    /// Creates a missing result when the target record no longer exists.
    /// </summary>
    /// <param name="error">The error supplied to the operation.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static RateSaveResult Missing(string error) =>
        new(RateSaveStatus.Missing, [], error);

    /// <summary>
    /// Creates a failure result for non-validation persistence errors.
    /// </summary>
    /// <param name="error">The error supplied to the operation.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static RateSaveResult Failed(string error) =>
        new(RateSaveStatus.Failed, [], error);
}
