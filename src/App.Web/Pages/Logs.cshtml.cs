using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Options;
using App.Application.Logging;
using App.Application.Logging.Flatten;
using App.Application.Logs;
using App.Infrastructure.Logging;
using App.Web.Logging;

namespace App.Web.Pages;

public class LogsModel : PageModel
{
    private static readonly string[] levels = ["All", .. Enum.GetNames<LogSeverity>()];

    private readonly ILogViewerService logViewerService;
    private readonly string? repositoryRoot;
    private readonly string logDirectory;
    private readonly long MaxFolderKb;
    private readonly long MaxFileKb;

    public LogsModel(ILogViewerService logViewerService, IOptions<LogFileOptions> logFileOptions)
    {
        this.logViewerService = logViewerService;
        this.repositoryRoot = logFileOptions.Value.RepositoryRoot;
        this.logDirectory = logFileOptions.Value.Directory;
        this.MaxFolderKb = logFileOptions.Value.MaxFolderKb;
        this.MaxFileKb = logFileOptions.Value.MaxFileKb;
    }

    public string MaxFileSizeLabel => FormatKilobytes(this.MaxFileKb);

    public string MaxFolderSizeLabel => FormatKilobytes(this.MaxFolderKb);

    private static string FormatKilobytes(long kilobytes)
    {
        const long kilobytesPerMegabyte = 1024;

        if (kilobytes > 0 && kilobytes % kilobytesPerMegabyte == 0)
        {
            return $"{kilobytes / kilobytesPerMegabyte} MB";
        }

        return $"{kilobytes} KB";
    }

    [BindProperty(SupportsGet = true)]
    [Display(Name = "Log file")]
    public string? LogFile { get; set; }

    [BindProperty(SupportsGet = true)]
    public string Level { get; set; } = "All";

    [BindProperty(SupportsGet = true)]
    public string? RequestId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? SessionId { get; set; }

    [BindProperty(SupportsGet = true, Name = "q")]
    [Display(Name = "Search")]
    public string? Q { get; set; }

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

        LogFileDto? selected = LogFiles.FirstOrDefault(file =>
            string.Equals(file.FileName, LogFile, StringComparison.OrdinalIgnoreCase));

        if (selected is null)
        {
            selected = LogFiles[0];
            LogFile = selected.FileName;
        }

        Entries = await this.logViewerService.GetLogsAsync(
            selected.FileName,
            Level,
            RequestId,
            SessionId,
            Q,
            cancellationToken);
    }

    public IActionResult OnGetDownload(string? logFile)
    {
        string? fileName = Path.GetFileName(logFile);

        string path = Path.Combine(this.logDirectory, fileName!);

        if (!System.IO.File.Exists(path))
        {
            return NotFound();
        }

        FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        return File(stream, "application/x-ndjson", fileName);
    }

    public async Task<IActionResult> OnGetDownloadCsv(string? logFile, CancellationToken cancellationToken)
    {
        string? fileName = Path.GetFileName(logFile);

        if (string.IsNullOrEmpty(fileName))
        {
            return NotFound();
        }

        string path = Path.Combine(this.logDirectory, fileName);

        if (!System.IO.File.Exists(path))
        {
            return NotFound();
        }

        string downloadName = Path.ChangeExtension(fileName, ".csv");
        Response.ContentType = "text/csv; charset=utf-8";
        Response.Headers.ContentDisposition = $"attachment; filename=\"{downloadName}\"";

        await using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        await NdjsonCsvExporter.ExportAsync(stream, Response.Body, SerilogLogColumns.Page, cancellationToken);
        return new EmptyResult();
    }

    public string? SourceUrl(LogEntryDto entry)
    {
        if (string.IsNullOrWhiteSpace(this.repositoryRoot) ||
            string.IsNullOrWhiteSpace(entry.CallerFile) ||
            entry.CallerFile.Equals("Unknown", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        string path = entry.CallerFile.Replace('\\', '/').TrimStart('/');

        if (!path.StartsWith("src/", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        string? revision = CommitSha.IsSha(entry.Commit) ? entry.Commit : "master";
        string url = this.repositoryRoot.TrimEnd('/') + "/blob/" + revision + "/" + path;

        if (entry.CallerLine is { } line && line > 0)
        {
            url += "#L" + line.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        return url;
    }
}
