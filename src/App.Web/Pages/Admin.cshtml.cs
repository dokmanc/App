using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using App.Web.Logging;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace App.Web.Pages;

public class AdminModel : PageModel
{
    private readonly LoggingLevelSwitch levelSwitch;

    public AdminModel(LoggingLevelSwitch levelSwitch)
    {
        this.levelSwitch = levelSwitch;
    }

    [BindProperty]
    [Display(Name = "Minimum level")]
    [Required]
    public string Level { get; set; } = "Verbose";

    [TempData]
    public string? StatusMessage { get; set; }

    public IEnumerable<SelectListItem> LevelOptions =>
        LoggingLevelControl.LevelNames.Select(level => new SelectListItem(level, level, level == Level));

    public void OnGet()
    {
        Level = this.levelSwitch.MinimumLevel.ToString();
    }

    public IActionResult OnPost()
    {
        if (!LoggingLevelControl.TryParse(Level, out var parsed))
        {
            ModelState.AddModelError(nameof(Level), "Choose a valid log level.");
            return Page();
        }

        var previous = this.levelSwitch.MinimumLevel;
        this.levelSwitch.MinimumLevel = LogEventLevel.Warning;
        Log.Warning("Minimum log level changed from {PreviousLevel} to {Level}", previous, parsed);
        this.levelSwitch.MinimumLevel = parsed;
        StatusMessage = $"Minimum log level is now {parsed}. Restarting the app restores the value from configuration.";
        return RedirectToPage();
    }
}
