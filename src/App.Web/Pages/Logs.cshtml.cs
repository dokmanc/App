using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using RazorApp.Application.Logging;
using RazorApp.Application.Logs;

namespace RazorApp.Web.Pages;

public class LogsModel : PageModel
{
    private static readonly string[] Levels =
    [
        "All", "Verbose", "Debug", "Information", "Warning", "Error", "Fatal"
    ];

    private readonly ILogViewerService _logViewerService;

    public LogsModel(ILogViewerService logViewerService)
    {
        _logViewerService = logViewerService;
    }

    [BindProperty(SupportsGet = true)]
    [Display(Name = "Log file")]
    public string? LogFile { get; set; }

    [BindProperty(SupportsGet = true)]
    public string Level { get; set; } = "All";

    public IReadOnlyList<LogFileDto> LogFiles { get; private set; } = [];

    public IReadOnlyList<LogEntryDto> Entries { get; private set; } = [];

    public IEnumerable<SelectListItem> FileOptions =>
        LogFiles.Select(file => new SelectListItem(file.FileName, file.FileName));

    public IEnumerable<SelectListItem> LevelOptions =>
        Levels.Select(level => new SelectListItem(level, level, level == Level));

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        LogFiles = _logViewerService.ListLogFiles();

        if (string.IsNullOrWhiteSpace(Level))
        {
            Level = "All";
        }

        if (LogFiles.Count == 0)
        {
            LogFile = null;
            Entries = [];
            return;
        }

        var selected = LogFiles.FirstOrDefault(file =>
            string.Equals(file.FileName, LogFile, StringComparison.OrdinalIgnoreCase));

        if (selected is null)
        {
            selected = LogFiles[0];
            LogFile = selected.FileName;
        }

        Entries = await _logViewerService.GetLogsAsync(selected.FileName, Level, cancellationToken);
    }
}
