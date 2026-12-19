using App.Application.Logging;
using App.Application.Rates;
using App.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace App.Web.Pages.Rates;

/// <summary>
/// Full-page host for the shared _RateForm partial. The list page uses a modal,
/// so this is the escape hatch for when the form outgrows a dialog. It returns
/// to the caller's URL, which carries the list filter and scroll offset.
/// </summary>
public class EditModel : PageModel
{
    private readonly IRateService rateService;

    private readonly ILogger<EditModel> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="EditModel"/> class.
    /// </summary>
    /// <param name="rateService">
    /// The <see cref="IRateService"/> that loads and saves rates.
    /// </param>
    /// <param name="logger">
    /// The <see cref="ILogger{EditModel}"/> that receives timing entries.
    /// </param>
    public EditModel(IRateService rateService, ILogger<EditModel> logger)
    {
        this.rateService = rateService;
        this.logger = logger;
    }

    /// <summary>
    /// Gets or sets the form used for page input and rendering state.
    /// </summary>
    [BindProperty]
    public RateFormModel Form { get; set; } = new();

    /// <summary>
    /// Gets or sets the return url used for page input and rendering state.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    /// <summary>
    /// Gets or sets the status message displayed after page actions used for page input and rendering state.
    /// </summary>
    [TempData]
    public string? StatusMessage { get; set; }

    /// <summary>
    /// Gets the safe return url exposed to the Razor page.
    /// </summary>
    public string SafeReturnUrl =>
        !string.IsNullOrWhiteSpace(this.ReturnUrl) && this.Url.IsLocalUrl(this.ReturnUrl)
            ? this.ReturnUrl
            : this.Url.Page("/Rates/Index") ?? "/Rates";

    /// <summary>
    /// Handles HTTP GET requests for this page model.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="name">Name of the target item.</param>
    /// <param name="effectiveDate">Date on which the rate takes effect.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task<IActionResult> OnGetAsync(
        string? name,
        DateOnly? effectiveDate,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(name) || effectiveDate is null)
        {
            this.Form = new RateFormModel();
            return Page();
        }

        RateKey key = new(name, effectiveDate.Value);
        RateSnapshot? snapshot = await this.rateService.GetRateAsync(key, cancellationToken);

        if (snapshot is null)
        {
            this.Form = MissingForm(key);
            return Page();
        }

        this.Form = RateFormModel.FromSnapshot(snapshot);
        return Page();
    }

    /// <summary>
    /// Handles HTTP POST requests for this page model.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!this.ModelState.IsValid)
        {
            return Redisplay();
        }

        Rate rate = this.Form.ToRate();

        RateSaveResult result;

        if (this.Form.OriginalKey is { } originalKey)
        {
            using OperationTimer timer = new(this.logger, "Updating the rate");

            result = await this.rateService.UpdateAsync(
                originalKey,
                rate,
                this.Form.LoadedVersion,
                cancellationToken);

            timer.Stop();
        }
        else
        {
            result = await this.rateService.CreateAsync(rate, cancellationToken);
        }

        if (!result.Succeeded)
        {
            foreach (RateRuleViolation violation in result.Violations)
            {
                this.ModelState.AddModelError($"{nameof(this.Form)}.{violation.Field}", violation.Message);
            }

            // A stale row gets an alert offering a reload, not a summary line.
            if (result.IsStale)
            {
                this.Form.Conflict = result.Status == RateSaveStatus.Conflict;
                this.Form.Missing = result.Status == RateSaveStatus.Missing;
                this.Form.StaleMessage = result.Error;
                this.Form.ReloadUrl = this.ReloadUrl();
            }
            else if (result.Error is not null)
            {
                this.ModelState.AddModelError(string.Empty, result.Error);
            }

            return this.Redisplay();
        }

        this.StatusMessage = this.Form.OriginalKey is null
            ? $"Added rate '{rate.Name}'."
            : $"Saved rate '{rate.Name}'.";

        return Redirect(this.SafeReturnUrl);
    }

    /// <summary>
    /// Shows the rate form again with the posted values and any errors.
    /// </summary>
    private IActionResult Redisplay()
    {
        using OperationTimer timer = new(this.logger, "Re-displaying the rate screen");

        timer.Stop();
        return Page();
    }

    /// <summary>Form for a row that is no longer there: a message, and no fields.</summary>
    private RateFormModel MissingForm(RateKey key) => new()
    {
        OriginalName = key.Name,
        OriginalEffectiveDate = key.EffectiveDate,
        Missing = true,
        StaleMessage =
            $"Rate '{key.Name}' effective {RateRules.Format(key.EffectiveDate)} no longer exists. " +
            "It may have been deleted by someone else.",
    };

    /// <summary>Reloads this page on current values, dropping the posted edits.</summary>
    private string? ReloadUrl() => this.Form.OriginalKey is { } key
        ? this.Url.Page(
            "./Edit",
            new { name = key.Name, effectiveDate = key.EffectiveDate, returnUrl = this.ReturnUrl })
        : null;
}
