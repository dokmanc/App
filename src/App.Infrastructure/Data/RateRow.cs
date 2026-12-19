using App.Domain;

namespace App.Infrastructure.Data;

/// <summary>
/// Represents the nullable shape returned by SQL queries before conversion to domain rate snapshots.
/// </summary>
internal sealed class RateRow
{
    /// <summary>
    /// Gets or initializes the name used by this component.
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// Gets or initializes the amount used by this component.
    /// </summary>
    public decimal Amount { get; init; }

    /// <summary>
    /// Gets or initializes the effective date used by this component.
    /// </summary>
    public DateTime? EffectiveDate { get; init; }

    /// <summary>
    /// Gets or initializes the cancel date used by this component.
    /// </summary>
    public DateTime? CancelDate { get; init; }

    /// <summary>
    /// Gets or initializes the updated at used by this component.
    /// </summary>
    public DateTime? UpdatedAt { get; init; }

    /// <summary>
    /// Maps the stored <see cref="RateRow"/> record onto a <see cref="Rate"/>. Name and effective date are required by the application.
    /// </summary>
    /// <returns>The result of to rate.</returns>
    public Rate ToRate() =>
        new(
            this.Name!,
            this.Amount,
            DateOnly.FromDateTime(this.EffectiveDate!.Value),
            this.CancelDate is null
                ? RateRules.NeverCancels
                : DateOnly.FromDateTime(this.CancelDate.Value)
            );

    /// <summary>
    /// Maps the stored row onto a rate and the version it was read at.
    /// </summary>
    /// <returns>The result of to snapshot.</returns>
    public RateSnapshot ToSnapshot() =>
        new(ToRate(), RateVersion.FromTimestamp(this.UpdatedAt));
}
