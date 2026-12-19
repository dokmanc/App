namespace App.Domain;

/// <summary>
/// Represents a violation of a rate rule.
/// </summary>
/// <param name="Field">The field that violates the rule.</param>
/// <param name="Message">The violation message.</param>
public sealed record RateRuleViolation(string Field, string Message);
