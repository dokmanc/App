using System.ComponentModel.DataAnnotations;
using App.Application.Logging;
using App.Application.Rates;
using App.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace App.Web.Pages.Rates;

/// <summary>
/// Handles list, create, update, and delete workflows for rate management in the Razor page UI.
/// </summary>
public class IndexModel : PageModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="IndexModel"/> class.
    /// </summary>
    /// <param name="rateService">
    /// The <see cref="IRateService"/> that loads and saves rates.
    /// </param>
    /// <param name="logger">
    /// The <see cref="ILogger{IndexModel}"/> that receives timing entries.
    /// </param>
    public IndexModel(IRateService rateService, ILogger<IndexModel> logger)
    {
        this.rateService = rateService;
        this.logger = logger;
    }

    /// <summary>
    /// Gets or sets the search used for page input and rendering state.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    [Display(Name = "Rate name contains")]
    public string? Search { get; set; }

    /// <summary>
    /// Gets or sets scroll offset of the page container, round-tripped so the list keeps its
    /// place after a create, edit or delete post.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public int Scroll { get; set; }

    /// <summary>
    /// Gets or sets the form used for page input and rendering state.
    /// </summary>
    [BindProperty]
    public RateFormModel Form { get; set; } = new();

    /// <summary>Gets confirmation state for the delete dialog.</summary>
    public RateDeleteFormModel DeleteForm { get; private set; } = new();

    /// <summary>
    /// Gets or sets the status message displayed after page actions used for page input and rendering state.
    /// </summary>
    [TempData]
    public string? StatusMessage { get; set; }

    /// <summary>
    /// Gets the rates used by this index page model used for page input and rendering state.
    /// </summary>
    public IReadOnlyList<Rate> Rates { get; private set; } = [];

    /// <summary>
    /// Gets the load error used for page input and rendering state.
    /// </summary>
    public string? LoadError { get; private set; }

    /// <summary>
    /// Gets the delete error used for page input and rendering state.
    /// </summary>
    public string? DeleteError { get; private set; }

    /// <summary>Gets a value indicating whether true when the form posted back with errors and must reopen.</summary>
    public bool ShowForm { get; private set; }

    /// <summary>Gets a value indicating whether true when the delete dialog must reopen to report a stale row.</summary>
    public bool ShowDelete { get; private set; }

    /// <summary>
    /// Handles HTTP GET requests for this page model.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task that completes when the operation finishes.</returns>
    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
    }

    /// <summary>
    /// Fields for the dialog, read from the database rather than from the row
    /// the user clicked, so an edit always starts from current values.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="name">Name of the target item.</param>
    /// <param name="effectiveDate">Date on which the rate takes effect.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task<IActionResult> OnGetFormAsync(
        string? name,
        DateOnly? effectiveDate,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(name) || effectiveDate is null)
        {
            return FormPartial(new RateFormModel());
        }

        RateSnapshot? snapshot = await this.rateService.GetRateAsync(
            new RateKey(name, effectiveDate.Value),
            cancellationToken);

        return snapshot is null
            ? NotFound()
            : FormPartial(RateFormModel.FromSnapshot(snapshot));
    }

    /// <summary>
    /// Confirmation for the delete dialog, read fresh so the user sees current
    /// values and the post carries the version they saw.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="name">Name of the target item.</param>
    /// <param name="effectiveDate">Date on which the rate takes effect.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task<IActionResult> OnGetDeleteFormAsync(
        string? name,
        DateOnly? effectiveDate,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(name) || effectiveDate is null)
        {
            return NotFound();
        }

        RateSnapshot? snapshot = await this.rateService.GetRateAsync(
            new RateKey(name, effectiveDate.Value),
            cancellationToken);

        return snapshot is null
            ? NotFound()
            : Partial(
                "_RateDeleteBody",
                new RateDeleteBody(RateDeleteFormModel.FromSnapshot(snapshot), this.Search, this.Scroll));
    }

    /// <summary>
    /// Handles HTTP POST requests for this page model.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        if (!this.ModelState.IsValid)
        {
            return await ReopenFormAsync(cancellationToken);
        }

        Rate rate = this.Form.ToRate();

        RateSaveResult result;

        if (this.Form.OriginalKey is { } originalKey)
        {
            using OperationTimer operationalTimer = new(this.logger, "Updating the rate");

            result = await this.rateService.UpdateAsync(
                originalKey,
                rate,
                this.Form.LoadedVersion,
                cancellationToken);

            operationalTimer.Stop();
        }
        else
        {
            result = await this.rateService.CreateAsync(rate, cancellationToken);
        }

        if (!result.Succeeded)
        {
            AddErrors(result);
            return await ReopenFormAsync(cancellationToken);
        }

        this.StatusMessage = this.Form.OriginalKey is null
            ? $"Added rate '{rate.Name}'."
            : $"Saved rate '{rate.Name}'.";

        return RedirectToList();
    }

    /// <summary>
    /// Handles HTTP POST requests for this page model.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="name">Name of the target item.</param>
    /// <param name="effectiveDate">Date on which the rate takes effect.</param>
    /// <param name="version">The version supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task<IActionResult> OnPostDeleteAsync(
        string? name,
        DateOnly? effectiveDate,
        string? version,
        CancellationToken cancellationToken)
    {
        // The edit form is a different form on the page, so its binding errors
        // are not part of this post.
        this.ModelState.Clear();
        this.Form = new RateFormModel();

        if (string.IsNullOrWhiteSpace(name) || effectiveDate is null)
        {
            this.DeleteError = "The rate to delete was not identified.";
            await LoadAsync(cancellationToken);
            return Page();
        }

        RateSaveResult result = await this.rateService.DeleteAsync(
            new RateKey(name, effectiveDate.Value),
            RateVersion.Parse(version),
            cancellationToken);

        // A row that is already gone is the outcome the user asked for, so it
        // ends on the list with a note rather than as a failure in the dialog.
        if (result.Status == RateSaveStatus.Missing)
        {
            this.StatusMessage = result.Error;
            return RedirectToList();
        }

        if (result.Status == RateSaveStatus.Conflict)
        {
            this.DeleteForm = new RateDeleteFormModel
            {
                Name = name,
                EffectiveDate = effectiveDate,
                Version = version,
                Conflict = true,
                StaleMessage = result.Error,
                ReloadUrl = ListUrl(),
            };

            this.ShowDelete = true;
            await LoadAsync(cancellationToken);
            return Page();
        }

        if (!result.Succeeded)
        {
            this.DeleteError = result.Error ?? string.Join(" ", result.Violations.Select(v => v.Message));
            await LoadAsync(cancellationToken);
            return Page();
        }

        this.StatusMessage = $"Deleted rate '{name}' effective {RateRules.Format(effectiveDate.Value)}.";
        return RedirectToList();
    }

    private readonly IRateService rateService;

    private readonly ILogger<IndexModel> logger;

    /// <summary>
    /// Redirects back to the rate list while preserving current query state.
    /// </summary>
    /// <returns>The value produced by this evaluation.</returns>
    private RedirectToPageResult RedirectToList() =>
        RedirectToPage("./Index", new { search = this.Search, scroll = this.Scroll });

    /// <summary>
    /// Returns the rate form partial with the supplied model and status values.
    /// </summary>
    /// <param name="form">The form supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
    private PartialViewResult FormPartial(RateFormModel form)
    {
        SetReloadUrl(form);
        return Partial("_RateFormBody", new RateFormBody(form, this.Search, this.Scroll));
    }

    /// <summary>
    /// The alert's reload link doubles as the escape hatch: the dialog hijacks
    /// it, and without scripting it opens the full page on current values.
    /// </summary>
    private void SetReloadUrl(RateFormModel form)
    {
        if (form.OriginalKey is not { } key)
        {
            return;
        }

        form.ReloadUrl = this.Url.Page(
            "./Edit",
            new { name = key.Name, effectiveDate = key.EffectiveDate, returnUrl = this.ListUrl() });
    }

    /// <summary>
    /// Retrieves the available url set.
    /// </summary>
    /// <returns>The value produced by this evaluation.</returns>
    private string? ListUrl() => this.Url.Page("./Index", new { search = this.Search, scroll = this.Scroll });

    /// <summary>
    /// Reloads list state and reopens the rate form with validation feedback.
    /// </summary>
    private async Task<IActionResult> ReopenFormAsync(CancellationToken cancellationToken)
    {
        using OperationTimer timer = new(this.logger, "Re-displaying the rate screen");

        this.ShowForm = true;
        await LoadAsync(cancellationToken);
        timer.Stop();

        return Page();
    }

    /// <summary>
    /// Adds errors.
    /// </summary>
    /// <param name="result">The result supplied to the operation.</param>
    private void AddErrors(RateSaveResult result)
    {
        foreach (RateRuleViolation violation in result.Violations)
        {
            this.ModelState.AddModelError($"{nameof(this.Form)}.{violation.Field}", violation.Message);
        }

        // A stale row is reported as an alert offering a reload, not as a line
        // in the validation summary.
        if (result.IsStale)
        {
            this.Form.Conflict = result.Status == RateSaveStatus.Conflict;
            this.Form.Missing = result.Status == RateSaveStatus.Missing;
            this.Form.StaleMessage = result.Error;
            this.SetReloadUrl(this.Form);
            return;
        }

        if (result.Error is not null)
        {
            this.ModelState.AddModelError(string.Empty, result.Error);
        }
    }

    /// <summary>
    /// Loads async.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task that completes when the operation finishes.</returns>
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        RateListResult result = await this.rateService.GetRatesAsync(this.Search, cancellationToken);

        this.Rates = result.Rates;
        this.LoadError = result.Error;
    }
}
