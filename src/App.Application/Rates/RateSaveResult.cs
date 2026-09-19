using RazorApp.Domain;

namespace RazorApp.Application.Rates;

public sealed record RateSaveResult
{
    private RateSaveResult(
        RateSaveStatus status,
        IReadOnlyList<RateRuleViolation> violations,
        string? error)
    {
        Status = status;
        Violations = violations;
        Error = error;
    }

    public RateSaveStatus Status { get; }

    public bool Succeeded => Status == RateSaveStatus.Success;

    /// <summary>True when the row moved on and the form should offer a reload.</summary>
    public bool IsStale => Status is RateSaveStatus.Conflict or RateSaveStatus.Missing;

    /// <summary>Rule or uniqueness failures that belong to a specific field.</summary>
    public IReadOnlyList<RateRuleViolation> Violations { get; }

    /// <summary>Failure that is not tied to a field, such as a database error.</summary>
    public string? Error { get; }

    public static RateSaveResult Success { get; } = new(RateSaveStatus.Success, [], null);

    public static RateSaveResult Invalid(IReadOnlyList<RateRuleViolation> violations) =>
        new(RateSaveStatus.Invalid, violations, null);

    public static RateSaveResult Invalid(string field, string message) =>
        new(RateSaveStatus.Invalid, [new RateRuleViolation(field, message)], null);

    public static RateSaveResult Conflict(string error) =>
        new(RateSaveStatus.Conflict, [], error);

    public static RateSaveResult Missing(string error) =>
        new(RateSaveStatus.Missing, [], error);

    public static RateSaveResult Failed(string error) =>
        new(RateSaveStatus.Failed, [], error);
}
