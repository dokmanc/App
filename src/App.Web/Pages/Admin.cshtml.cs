using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Options;
using App.Infrastructure.Logging;
using App.Web.Logging;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace App.Web.Pages;

public class AdminModel : PageModel
{
    private readonly LoggingLevelSwitch levelSwitch;
    private readonly BuildInfo buildInfo;
    private readonly string? repositoryRoot;

    public AdminModel(
        LoggingLevelSwitch levelSwitch,
        BuildInfo buildInfo,
        IOptions<LogFileOptions> logFileOptions)
    {
        this.levelSwitch = levelSwitch;
        this.buildInfo = buildInfo;
        this.repositoryRoot = logFileOptions.Value.RepositoryRoot;
    }

    [BindProperty]
    [Display(Name = "Minimum level")]
    [Required]
    public string Level { get; set; } = "Verbose";

    [TempData]
    public string? StatusMessage { get; set; }

    public IEnumerable<SelectListItem> LevelOptions =>
        LoggingLevelControl.LevelNames.Select(level => new SelectListItem(level, level, level == Level));

    public string? Commit => this.buildInfo.Commit;

    public DateTimeOffset? LastBuildUtc => this.buildInfo.LastBuildUtc;

    public string? CommitUrl
    {
        get
        {
            if (string.IsNullOrWhiteSpace(this.repositoryRoot) || !CommitSha.IsSha(Commit))
            {
                return null;
            }

            return this.repositoryRoot.TrimEnd('/') + "/tree/" + Commit;
        }
    }

    public string? LastBuildDisplay =>
        LastBuildUtc is { } lastBuild
            ? LocalTimestamp.Format(lastBuild, LocalTimestamp.Seconds)
            : null;

    public void OnGet()
    {
        Level = this.levelSwitch.MinimumLevel.ToString();
    }

    public IActionResult OnPost()
    {
        if (!LoggingLevelControl.TryParse(Level, out LogEventLevel parsed))
        {
            ModelState.AddModelError(nameof(Level), "Choose a valid log level.");
            return Page();
        }

        LogEventLevel previous = this.levelSwitch.MinimumLevel;
        this.levelSwitch.MinimumLevel = LogEventLevel.Warning;
        Log.Warning("Minimum log level changed from {PreviousLevel} to {Level}", previous, parsed);
        this.levelSwitch.MinimumLevel = parsed;
        StatusMessage = $"Minimum log level is now {parsed}. Restarting the app restores the value from configuration.";
        return RedirectToPage();
    }

    public IActionResult OnPostForceError()
    {
        LogEventLevel previous = this.levelSwitch.MinimumLevel;
        this.levelSwitch.MinimumLevel = LogEventLevel.Error;

        try
        {
            throw new InvalidOperationException("Manual error forced from the control panel.");
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Manual error forced from the control panel.");
        }
        finally
        {
            this.levelSwitch.MinimumLevel = previous;
        }

        StatusMessage = "Logged an Error event with an exception.";
        return RedirectToPage();
    }
}
