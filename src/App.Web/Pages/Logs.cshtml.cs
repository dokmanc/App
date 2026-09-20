using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Options;
using App.Application.Logging;
using App.Application.Logs;
using App.Infrastructure.Logging;

namespace App.Web.Pages;

public class LogsModel : PageModel
{
    private static readonly string[] levels =
    [
        "All", "Verbose", "Debug", "Information", "Warning", "Error", "Fatal"
    ];

    private readonly ILogViewerService logViewerService;
    private readonly string? repositoryPrefix;

    public LogsModel(ILogViewerService logViewerService, IOptions<LogFileOptions> logFileOptions)
    {
        this.logViewerService = logViewerService;
        this.repositoryPrefix = logFileOptions.Value.RepositoryPrefix;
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
        levels.Select(level => new SelectListItem(level, level, level == Level));

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        LogFiles = this.logViewerService.ListLogFiles();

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

        Entries = await this.logViewerService.GetLogsAsync(selected.FileName, Level, cancellationToken);
    }

    public string? SourceUrl(LogEntryDto entry)
    {
        if (string.IsNullOrWhiteSpace(this.repositoryPrefix) ||
            string.IsNullOrWhiteSpace(entry.CallerFile) ||
            entry.CallerFile.Equals("Unknown", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var path = entry.CallerFile.Replace('\\', '/').TrimStart('/');

        if (!path.StartsWith("src/", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var url = this.repositoryPrefix.TrimEnd('/') + "/" + path;

        if (entry.CallerLine is { } line && line > 0)
        {
            url += "#L" + line.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        return url;
    }
}
