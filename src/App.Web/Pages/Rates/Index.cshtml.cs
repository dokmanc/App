using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using App.Application.Rates;
using App.Domain;

namespace App.Web.Pages.Rates;

public class IndexModel : PageModel
{
    private readonly IRateService rateService;

    public IndexModel(IRateService rateService)
    {
        this.rateService = rateService;
    }

    [BindProperty(SupportsGet = true)]
    [Display(Name = "Rate name contains")]
    public string? Search { get; set; }

    /// <summary>
    /// Scroll offset of the page container, round-tripped so the list keeps its
    /// place after a create, edit or delete post.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public int Scroll { get; set; }

    [BindProperty]
    public RateFormModel Form { get; set; } = new();

    /// <summary>Confirmation state for the delete dialog.</summary>
    public RateDeleteFormModel DeleteForm { get; private set; } = new();

    [TempData]
    public string? StatusMessage { get; set; }

    public IReadOnlyList<Rate> Rates { get; private set; } = [];

    public int UnkeyedRows { get; private set; }

    public string? LoadError { get; private set; }

    public string? DeleteError { get; private set; }

    /// <summary>True when the form posted back with errors and must reopen.</summary>
    public bool ShowForm { get; private set; }

    /// <summary>True when the delete dialog must reopen to report a stale row.</summary>
    public bool ShowDelete { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
    }

    /// <summary>
    /// Fields for the dialog, read from the database rather than from the row
    /// the user clicked, so an edit always starts from current values.
    /// </summary>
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
                new RateDeleteBody(RateDeleteFormModel.FromSnapshot(snapshot), Search, Scroll));
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return await ReopenFormAsync(cancellationToken);
        }

        Rate rate = Form.ToRate();
        RateSaveResult result = Form.OriginalKey is { } originalKey
            ? await this.rateService.UpdateAsync(originalKey, rate, Form.LoadedVersion, cancellationToken)
            : await this.rateService.CreateAsync(rate, cancellationToken);

        if (!result.Succeeded)
        {
            AddErrors(result);
            return await ReopenFormAsync(cancellationToken);
        }

        StatusMessage = Form.OriginalKey is null
            ? $"Added rate '{rate.Name}'."
            : $"Saved rate '{rate.Name}'.";

        return RedirectToList();
    }

    public async Task<IActionResult> OnPostDeleteAsync(
        string? name,
        DateOnly? effectiveDate,
        string? version,
        CancellationToken cancellationToken)
    {
        // The edit form is a different form on the page, so its binding errors
        // are not part of this post.
        ModelState.Clear();
        Form = new RateFormModel();

        if (string.IsNullOrWhiteSpace(name) || effectiveDate is null)
        {
            DeleteError = "The rate to delete was not identified.";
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
            StatusMessage = result.Error;
            return RedirectToList();
        }

        if (result.Status == RateSaveStatus.Conflict)
        {
            DeleteForm = new RateDeleteFormModel
            {
                Name = name,
                EffectiveDate = effectiveDate,
                Version = version,
                Conflict = true,
                StaleMessage = result.Error,
                ReloadUrl = ListUrl()
            };

            ShowDelete = true;
            await LoadAsync(cancellationToken);
            return Page();
        }

        if (!result.Succeeded)
        {
            DeleteError = result.Error ?? string.Join(" ", result.Violations.Select(v => v.Message));
            await LoadAsync(cancellationToken);
            return Page();
        }

        StatusMessage = $"Deleted rate '{name}' effective {RateRules.Format(effectiveDate.Value)}.";
        return RedirectToList();
    }

    private IActionResult RedirectToList() =>
        RedirectToPage("./Index", new { search = Search, scroll = Scroll });

    private PartialViewResult FormPartial(RateFormModel form)
    {
        SetReloadUrl(form);
        return Partial("_RateFormBody", new RateFormBody(form, Search, Scroll));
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

        form.ReloadUrl = Url.Page(
            "./Edit",
            new { name = key.Name, effectiveDate = key.EffectiveDate, returnUrl = ListUrl() });
    }

    private string? ListUrl() => Url.Page("./Index", new { search = Search, scroll = Scroll });

    private async Task<IActionResult> ReopenFormAsync(CancellationToken cancellationToken)
    {
        ShowForm = true;
        await LoadAsync(cancellationToken);
        return Page();
    }

    private void AddErrors(RateSaveResult result)
    {
        foreach (RateRuleViolation violation in result.Violations)
        {
            ModelState.AddModelError($"{nameof(Form)}.{violation.Field}", violation.Message);
        }

        // A stale row is reported as an alert offering a reload, not as a line
        // in the validation summary.
        if (result.IsStale)
        {
            Form.Conflict = result.Status == RateSaveStatus.Conflict;
            Form.Missing = result.Status == RateSaveStatus.Missing;
            Form.StaleMessage = result.Error;
            SetReloadUrl(Form);
            return;
        }

        if (result.Error is not null)
        {
            ModelState.AddModelError(string.Empty, result.Error);
        }
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        RateListResult result = await this.rateService.GetRatesAsync(Search, cancellationToken);

        Rates = result.Rates;
        UnkeyedRows = result.UnkeyedRows;
        LoadError = result.Error;
    }
}
