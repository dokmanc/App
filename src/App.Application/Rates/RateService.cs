using Microsoft.Extensions.Logging;
using App.Application.Abstractions;
using App.Domain;

namespace App.Application.Rates;

/// <summary>
/// Implements rate-management use cases, including validation, optimistic concurrency messaging, and error handling.
/// </summary>
public sealed class RateService : IRateService
{
    // Unexpected failures are logged in full; the caller gets a message that
    // does not carry database or driver detail to the browser.
    private const string LoadFailed = "See the Logs page for details.";
    private const string SaveFailed = "The rate could not be saved. See the Logs page for details.";
    private const string DeleteFailed = "The rate could not be deleted. See the Logs page for details.";

    private const string UpdateConflictMessage =
        "This rate was changed by someone else since you opened it. " +
        "Your changes were not saved.";

    private const string UpdateMissingMessage =
        "This rate no longer exists. Refresh the page to see the current list.";

    private const string DeleteConflictMessage =
        "This rate was changed by someone else since you opened it, so it was not deleted.";

    private const string DeleteMissingMessage =
        "This rate had already been deleted by someone else.";

    private readonly IRateRepository repository;
    private readonly TimeProvider timeProvider;
    private readonly ILogger<RateService> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="RateService"/> class.
    /// </summary>
    public RateService(
        IRateRepository repository,
        TimeProvider timeProvider,
        ILogger<RateService> logger)
    {
        this.repository = repository;
        this.timeProvider = timeProvider;
        this.logger = logger;
    }

    /// <summary>     /// Executes get rates async.     /// </summary>
    public async Task<RateListResult> GetRatesAsync(
        string? nameFilter,
        CancellationToken cancellationToken = default)
    {
        try
        {
            RatePage page = await this.repository.ListAsync(Normalize(nameFilter), cancellationToken);
            return RateListResult.From(page);
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Loading rates failed.");
            return RateListResult.Failed(LoadFailed);
        }
    }

    /// <summary>     /// Executes get rate async.     /// </summary>
    public async Task<RateSnapshot?> GetRateAsync(
        RateKey key,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await this.repository.FindAsync(key, cancellationToken);
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Loading rate {RateName} failed.", key.Name);
            return null;
        }
    }

    /// <summary>     /// Executes create async.     /// </summary>
    public async Task<RateSaveResult> CreateAsync(
        Rate rate,
        CancellationToken cancellationToken = default)
    {
        rate = Clean(rate);

        IReadOnlyList<RateRuleViolation> violations = Validate(rate);

        if (violations.Count > 0)
        {
            return RateSaveResult.Invalid(violations);
        }

        try
        {
            if (await this.repository.CountAsync(rate.Key, cancellationToken) > 0)
            {
                return DuplicateKey(rate.Key);
            }

            int inserted = await this.repository.InsertAsync(rate, NextVersion(), cancellationToken);
            return inserted == 1
                ? RateSaveResult.Success
                : RateSaveResult.Failed($"Insert affected {inserted} rows instead of 1.");
        }
        catch (DuplicateRateException)
        {
            return DuplicateKey(rate.Key);
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Creating rate {RateName} failed.", rate.Name);
            return RateSaveResult.Failed(SaveFailed);
        }
    }

    /// <summary>     /// Executes update async.     /// </summary>
    public async Task<RateSaveResult> UpdateAsync(
        RateKey originalKey,
        Rate rate,
        RateVersion expected,
        CancellationToken cancellationToken = default)
    {
        rate = Clean(rate);

        List<RateRuleViolation> violations = new(Validate(rate));

        if (!RateRules.IsSameName(originalKey.Name, rate.Name))
        {
            violations.Add(new RateRuleViolation(RateFields.Name, RateRules.NameImmutableMessage));
        }

        if (violations.Count > 0)
        {
            return RateSaveResult.Invalid(violations);
        }

        try
        {
            bool keyChanged = originalKey != rate.Key;

            if (keyChanged && await this.repository.CountAsync(rate.Key, cancellationToken) > 0)
            {
                return DuplicateKey(rate.Key);
            }

            // The version is checked by the update itself, so nothing can slip
            // in between a check and the write.
            int updated = await this.repository.UpdateAsync(
                originalKey,
                rate,
                expected,
                NextVersion(),
                cancellationToken);

            return updated switch
            {
                1 => RateSaveResult.Success,
                0 => await ExplainMissedWriteAsync(
                    originalKey,
                    UpdateConflictMessage,
                    UpdateMissingMessage,
                    cancellationToken),
                _ => RateSaveResult.Failed($"Update affected {updated} rows instead of 1.")
            };
        }
        catch (DuplicateRateException)
        {
            return DuplicateKey(rate.Key);
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Updating rate {RateName} failed.", originalKey.Name);
            return RateSaveResult.Failed(SaveFailed);
        }
    }

    /// <summary>     /// Executes delete async.     /// </summary>
    public async Task<RateSaveResult> DeleteAsync(
        RateKey key,
        RateVersion expected,
        CancellationToken cancellationToken = default)
    {
        try
        {
            int deleted = await this.repository.DeleteAsync(key, expected, cancellationToken);

            return deleted switch
            {
                1 => RateSaveResult.Success,
                0 => await ExplainMissedWriteAsync(
                    key,
                    DeleteConflictMessage,
                    DeleteMissingMessage,
                    cancellationToken),
                _ => RateSaveResult.Failed($"Delete affected {deleted} rows instead of 1.")
            };
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Deleting rate {RateName} failed.", key.Name);
            return RateSaveResult.Failed(DeleteFailed);
        }
    }

    /// <summary>     /// Executes validate.     /// </summary>
    private IReadOnlyList<RateRuleViolation> Validate(Rate rate)
    {
        List<RateRuleViolation> violations = new(
            RateRules.Validate(rate.EffectiveDate, rate.CancelDate, Today()));

        if (string.IsNullOrWhiteSpace(rate.Name))
        {
            violations.Add(new RateRuleViolation(RateFields.Name, "Rate name is required."));
        }

        return violations;
    }

    /// <summary>
    /// A write that touched no rows means either the key or the version failed
    /// to match, so one read tells a deleted row apart from one that another
    /// session saved first.
    /// </summary>
    private async Task<RateSaveResult> ExplainMissedWriteAsync(
        RateKey key,
        string conflictMessage,
        string missingMessage,
        CancellationToken cancellationToken)
    {
        RateSnapshot? current = await this.repository.FindAsync(key, cancellationToken);

        return current is null
            ? RateSaveResult.Missing(missingMessage)
            : RateSaveResult.Conflict(conflictMessage);
    }

    /// <summary>
    /// Executes nextversion.
    /// </summary>
    /// <returns>The computed result.</returns>
    private RateVersion NextVersion() => RateVersion.Stamp(this.timeProvider.GetUtcNow());

    /// <summary>
    /// Executes duplicatekey.
    /// </summary>
    /// <param name="key">The k ey value.</param>
    /// <returns>The computed result.</returns>
    private static RateSaveResult DuplicateKey(RateKey key) =>
        RateSaveResult.Invalid(
            RateFields.EffectiveDate,
            $"Rate '{key.Name}' already has an effective date of {RateRules.Format(key.EffectiveDate)}.");

    /// <summary>
    /// Executes clean.
    /// </summary>
    /// <param name="rate">The rate value.</param>
    /// <returns>The computed result.</returns>
    private static Rate Clean(Rate rate) => rate with { Name = rate.Name?.Trim() ?? string.Empty };

    /// <summary>
    /// Executes normalize.
    /// </summary>
    /// <param name="value">The value value.</param>
    /// <returns>The computed result.</returns>
    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>
    /// Converts the current value into d ay.
    /// </summary>
    /// <returns>The computed result.</returns>
    private DateOnly Today() => DateOnly.FromDateTime(this.timeProvider.GetLocalNow().Date);
}
