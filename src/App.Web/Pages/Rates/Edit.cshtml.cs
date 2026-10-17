using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using App.Application.Rates;
using App.Domain;

namespace App.Web.Pages.Rates;

/// <summary>
/// Full-page host for the shared _RateForm partial. The list page uses a modal,
/// so this is the escape hatch for when the form outgrows a dialog. It returns
/// to the caller's URL, which carries the list filter and scroll offset.
/// </summary>
public class EditModel : PageModel
{
    private readonly IRateService rateService;

    public EditModel(IRateService rateService)
    {
        this.rateService = rateService;
    }

    [BindProperty]
    public RateFormModel Form { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    [TempData]
    public string? StatusMessage { get; set; }

    public string SafeReturnUrl =>
        !string.IsNullOrWhiteSpace(ReturnUrl) && Url.IsLocalUrl(ReturnUrl)
            ? ReturnUrl
            : Url.Page("/Rates/Index") ?? "/Rates";

    public async Task<IActionResult> OnGetAsync(
        string? name,
        DateOnly? effectiveDate,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(name) || effectiveDate is null)
        {
            Form = new RateFormModel();
            return Page();
        }

        RateKey key = new(name, effectiveDate.Value);
        RateSnapshot? snapshot = await this.rateService.GetRateAsync(key, cancellationToken);

        if (snapshot is null)
        {
            Form = MissingForm(key);
            return Page();
        }

        Form = RateFormModel.FromSnapshot(snapshot);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        Rate rate = Form.ToRate();
        RateSaveResult result = Form.OriginalKey is { } originalKey
            ? await this.rateService.UpdateAsync(originalKey, rate, Form.LoadedVersion, cancellationToken)
            : await this.rateService.CreateAsync(rate, cancellationToken);

        if (!result.Succeeded)
        {
            foreach (RateRuleViolation violation in result.Violations)
            {
                ModelState.AddModelError($"{nameof(Form)}.{violation.Field}", violation.Message);
            }

            // A stale row gets an alert offering a reload, not a summary line.
            if (result.IsStale)
            {
                Form.Conflict = result.Status == RateSaveStatus.Conflict;
                Form.Missing = result.Status == RateSaveStatus.Missing;
                Form.StaleMessage = result.Error;
                Form.ReloadUrl = ReloadUrl();
            }
            else if (result.Error is not null)
            {
                ModelState.AddModelError(string.Empty, result.Error);
            }

            return Page();
        }

        StatusMessage = Form.OriginalKey is null
            ? $"Added rate '{rate.Name}'."
            : $"Saved rate '{rate.Name}'.";

        return Redirect(SafeReturnUrl);
    }

    /// <summary>Form for a row that is no longer there: a message, and no fields.</summary>
    private RateFormModel MissingForm(RateKey key) => new()
    {
        OriginalName = key.Name,
        OriginalEffectiveDate = key.EffectiveDate,
        Missing = true,
        StaleMessage =
            $"Rate '{key.Name}' effective {RateRules.Format(key.EffectiveDate)} no longer exists. " +
            "It may have been deleted by someone else."
    };

    /// <summary>Reloads this page on current values, dropping the posted edits.</summary>
    private string? ReloadUrl() => Form.OriginalKey is { } key
        ? Url.Page(
            "./Edit",
            new { name = key.Name, effectiveDate = key.EffectiveDate, returnUrl = ReturnUrl })
        : null;
}
