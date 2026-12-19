using App.Domain;

namespace App.Infrastructure.Data;

/// <summary>
/// Represents the nullable shape returned by SQL queries before conversion to domain rate snapshots.
/// </summary>
internal sealed class RateRow
{
    /// <summary>
    /// Gets or sets the name used by this component.
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// Gets or sets the amount used by this component.
    /// </summary>
    public decimal Amount { get; init; }

    /// <summary>
    /// Gets or sets the effective date used by this component.
    /// </summary>
    public DateTime? EffectiveDate { get; init; }

    /// <summary>
    /// Gets or sets the cancel date used by this component.
    /// </summary>
    public DateTime? CancelDate { get; init; }

    /// <summary>
    /// Gets or sets the updated at used by this component.
    /// </summary>
    public DateTime? UpdatedAt { get; init; }

    /// <summary>
    /// Maps the stored <see cref="RateRow"/> record onto a <see cref="Rate"/>. Name and effective date are required by the application.
    /// </summary>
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
    public RateSnapshot ToSnapshot() =>
        new(ToRate(), RateVersion.FromTimestamp(this.UpdatedAt));
}
