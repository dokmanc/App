using App.Application.Abstractions;
using App.Domain;
using Microsoft.Extensions.Logging;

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
    /// <param name="repository">The repository supplied to the operation.</param>
    /// <param name="timeProvider">The time provider supplied to the operation.</param>
    /// <param name="logger">The logger supplied to the operation.</param>
    public RateService(
        IRateRepository repository,
        TimeProvider timeProvider,
        ILogger<RateService> logger)
    {
        this.repository = repository;
        this.timeProvider = timeProvider;
        this.logger = logger;
    }

    /// <summary>
    /// Retrieves rates, applying optional name filtering and error handling.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="nameFilter">The name filter supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task<RateListResult> GetRatesAsync(
        string? nameFilter,
        CancellationToken cancellationToken = default)
    {
        try
        {
            IReadOnlyList<Rate> rates = await this.repository.ListAsync(Normalize(nameFilter), cancellationToken);
            return RateListResult.From(rates);
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Loading rates failed.");
            return RateListResult.Failed(LoadFailed);
        }
    }

    /// <summary>
    /// Retrieves a single rate snapshot by key when it exists.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="key">Key identifying the target item.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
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

    /// <summary>
    /// Creates a rate after normalization and business-rule validation.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="rate">Rate to process.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task<RateSaveResult> CreateAsync(
        Rate rate,
        CancellationToken cancellationToken = default)
    {
        rate = Clean(rate);

        IReadOnlyList<RateRuleViolation> violations = this.Validate(rate);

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

            int inserted = await this.repository.InsertAsync(rate, this.NextVersion(), cancellationToken);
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

    /// <summary>
    /// Updates a rate using optimistic-concurrency checks and validation rules.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="originalKey">The original key supplied to the operation.</param>
    /// <param name="rate">Rate to process.</param>
    /// <param name="expected">The expected supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task<RateSaveResult> UpdateAsync(
        RateKey originalKey,
        Rate rate,
        RateVersion expected,
        CancellationToken cancellationToken = default)
    {
        rate = Clean(rate);

        List<RateRuleViolation> violations = new(this.Validate(rate));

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
                this.NextVersion(),
                cancellationToken);

            return updated switch
            {
                1 => RateSaveResult.Success,
                0 => await ExplainMissedWriteAsync(
                    originalKey,
                    UpdateConflictMessage,
                    UpdateMissingMessage,
                    cancellationToken),
                _ => RateSaveResult.Failed($"Update affected {updated} rows instead of 1."),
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

    /// <summary>
    /// Deletes a rate using optimistic-concurrency checks.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="key">Key identifying the target item.</param>
    /// <param name="expected">The expected supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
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
                _ => RateSaveResult.Failed($"Delete affected {deleted} rows instead of 1."),
            };
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Deleting rate {RateName} failed.", key.Name);
            return RateSaveResult.Failed(DeleteFailed);
        }
    }

    /// <summary>
    /// Builds a duplicate-key validation result for the supplied rate.
    /// </summary>
    /// <param name="key">Domain key identifying the target record.</param>
    /// <returns>The value produced by this evaluation.</returns>
    private static RateSaveResult DuplicateKey(RateKey key) =>
        RateSaveResult.Invalid(
            RateFields.EffectiveDate,
            $"Rate '{key.Name}' already has an effective date of {RateRules.Format(key.EffectiveDate)}.");

    /// <summary>
    /// Normalizes user-provided rate fields before validation and persistence.
    /// </summary>
    /// <param name="rate">Rate entity being validated or persisted.</param>
    /// <returns>The value produced by this evaluation.</returns>
    private static Rate Clean(Rate rate) => rate with { Name = rate.Name.Trim() };

    /// <summary>
    /// Normalizes optional text by trimming and collapsing empty values to null.
    /// </summary>
    /// <param name="value">Input value to evaluate or transform.</param>
    /// <returns>The value produced by this evaluation.</returns>
    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>
    /// Validates input and returns any business-rule violations.
    /// </summary>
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
    /// Generates a new version token based on the current UTC timestamp.
    /// </summary>
    /// <returns>The value produced by this evaluation.</returns>
    private RateVersion NextVersion() => RateVersion.Stamp(this.timeProvider.GetUtcNow());

    /// <summary>
    /// Returns today's local date from the configured <see cref="TimeProvider"/>.
    /// </summary>
    /// <returns>The current local calendar date.</returns>
    private DateOnly Today() => DateOnly.FromDateTime(this.timeProvider.GetLocalNow().Date);
}
