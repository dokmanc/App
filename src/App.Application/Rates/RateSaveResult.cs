using App.Domain;

namespace App.Application.Rates;

public sealed record RateSaveResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RateSaveResult"/> record.
    /// </summary>
    private RateSaveResult(
        RateSaveStatus status,
        IReadOnlyList<RateRuleViolation> violations,
        string? error)
    {
        Status = status;
        Violations = violations;
        Error = error;
    }

    /// <summary>
    /// Gets the status produced by this type.
    /// </summary>
    public RateSaveStatus Status { get; }

    /// <summary>
    /// Gets the succeeded.
    /// </summary>
    public bool Succeeded => Status == RateSaveStatus.Success;

    /// <summary>True when the row moved on and the form should offer a reload.</summary>
    public bool IsStale => Status is RateSaveStatus.Conflict or RateSaveStatus.Missing;

    /// <summary>Rule or uniqueness failures that belong to a specific field.</summary>
    public IReadOnlyList<RateRuleViolation> Violations { get; }

    /// <summary>Failure that is not tied to a field, such as a database error.</summary>
    public string? Error { get; }

    /// <summary>
    /// Gets the success produced by this type.
    /// </summary>
    public static RateSaveResult Success { get; } = new(RateSaveStatus.Success, [], null);

    /// <summary>
    /// Executes invalid.
    /// </summary>
    /// <param name="violations">The violations value.</param>
    /// <returns>The computed result.</returns>
    public static RateSaveResult Invalid(IReadOnlyList<RateRuleViolation> violations) =>
        new(RateSaveStatus.Invalid, violations, null);

    /// <summary>
    /// Executes invalid.
    /// </summary>
    /// <param name="field">The field value.</param>
    /// <param name="message">The message value.</param>
    /// <returns>The computed result.</returns>
    public static RateSaveResult Invalid(string field, string message) =>
        new(RateSaveStatus.Invalid, [new RateRuleViolation(field, message)], null);

    /// <summary>
    /// Executes conflict.
    /// </summary>
    /// <param name="error">The error value.</param>
    /// <returns>The computed result.</returns>
    public static RateSaveResult Conflict(string error) =>
        new(RateSaveStatus.Conflict, [], error);

    /// <summary>
    /// Executes missing.
    /// </summary>
    /// <param name="error">The error value.</param>
    /// <returns>The computed result.</returns>
    public static RateSaveResult Missing(string error) =>
        new(RateSaveStatus.Missing, [], error);

    /// <summary>
    /// Executes failed.
    /// </summary>
    /// <param name="error">The error value.</param>
    /// <returns>The computed result.</returns>
    public static RateSaveResult Failed(string error) =>
        new(RateSaveStatus.Failed, [], error);
}
