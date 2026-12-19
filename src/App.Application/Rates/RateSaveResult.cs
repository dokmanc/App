using App.Domain;

namespace App.Application.Rates;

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
    /// Gets the status used by this component.
    /// </summary>
    public RateSaveStatus Status { get; }

    /// <summary>
    /// Gets the succeeded used by this component.
    /// </summary>
    public bool Succeeded => this.Status == RateSaveStatus.Success;

    /// <summary>True when the row moved on and the form should offer a reload.</summary>
    public bool IsStale => this.Status is RateSaveStatus.Conflict or RateSaveStatus.Missing;

    /// <summary>Rule or uniqueness failures that belong to a specific field.</summary>
    public IReadOnlyList<RateRuleViolation> Violations { get; }

    /// <summary>Failure that is not tied to a field, such as a database error.</summary>
    public string? Error { get; }

    /// <summary>
    /// Gets the success used by this component.
    /// </summary>
    public static RateSaveResult Success { get; } = new(RateSaveStatus.Success, [], null);

    /// <summary>
    /// Creates an invalid result containing field-level validation failures.
    /// </summary>
    /// <param name="violations">The violations parameter.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static RateSaveResult Invalid(IReadOnlyList<RateRuleViolation> violations) =>
        new(RateSaveStatus.Invalid, violations, null);

    /// <summary>
    /// Creates an invalid result containing field-level validation failures.
    /// </summary>
    /// <param name="field">The field parameter.</param>
    /// <param name="message">The message parameter.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static RateSaveResult Invalid(string field, string message) =>
        new(RateSaveStatus.Invalid, [new RateRuleViolation(field, message)], null);

    /// <summary>
    /// Creates a conflict result representing optimistic-concurrency failure.
    /// </summary>
    /// <param name="error">The error parameter.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static RateSaveResult Conflict(string error) =>
        new(RateSaveStatus.Conflict, [], error);

    /// <summary>
    /// Creates a missing result when the target record no longer exists.
    /// </summary>
    /// <param name="error">The error parameter.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static RateSaveResult Missing(string error) =>
        new(RateSaveStatus.Missing, [], error);

    /// <summary>
    /// Creates a failure result for non-validation persistence errors.
    /// </summary>
    /// <param name="error">The error parameter.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static RateSaveResult Failed(string error) =>
        new(RateSaveStatus.Failed, [], error);
}
