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

    public LogsModel(
        ILogViewerService logViewerService,
        IOptions<LogFileOptions> logFileOptions,
        IOptions<SplunkOptions> splunkOptions)
    {
        this.logViewerService = logViewerService;
        this.repositoryRoot = logFileOptions.Value.RepositoryRoot;
        this.logDirectory = logFileOptions.Value.Directory;
        this.MaxFolderKb = logFileOptions.Value.MaxFolderKb;
        this.MaxFileKb = logFileOptions.Value.MaxFileKb;
        this.SplunkWebUrl = ReadWebUrl(splunkOptions.Value.WebUrl);
    }

    public string? SplunkWebUrl { get; }

    private static string? ReadWebUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || !Uri.TryCreate(value.Trim(), UriKind.Absolute, out Uri? uri))
        {
            return null;
        }

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            return null;
        }

        return uri.AbsoluteUri;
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

    [BindProperty(SupportsGet = true)]
    public string? TraceId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? SpanId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? ConnectionId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? ActionId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? ActionName { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? RequestPath { get; set; }

    public sealed record ActiveLogFilter(string Label, string Value, string QueryName);

    public IReadOnlyList<ActiveLogFilter> ActiveFilters
    {
        get
        {
            List<ActiveLogFilter> filters = [];

            foreach (LogPropertyFilters.Definition definition in LogPropertyFilters.Scope)
            {
                AddActiveFilter(filters, definition.Label, PageValue(definition.QueryName), definition.QueryName);
            }

            foreach (LogPropertyFilters.Definition definition in LogPropertyFilters.Route)
            {
                AddActiveFilter(filters, definition.Label, PageValue(definition.QueryName), definition.QueryName);
            }

            return filters;
        }
    }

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
            ExtraFilters(),
            cancellationToken);
    }

    public Dictionary<string, string> LogRouteWith(string key, string? value)
    {
        Dictionary<string, string?> values = CurrentRouteValues();
        values[key] = value;
        return WithoutBlanks(values);
    }

    public LogPropertyFilters.Definition? FilterForExtra(string extraKey)
    {
        foreach (LogPropertyFilters.Definition definition in LogPropertyFilters.All)
        {
            if (string.Equals(definition.ExtraKey, extraKey, StringComparison.Ordinal))
            {
                return definition;
            }
        }

        return null;
    }

    private Dictionary<string, string> ExtraFilters()
    {
        Dictionary<string, string> filters = new(StringComparer.Ordinal);

        foreach (LogPropertyFilters.Definition definition in LogPropertyFilters.All)
        {
            string? value = FilterValue(definition.QueryName);

            if (!string.IsNullOrWhiteSpace(value))
            {
                filters[definition.QueryName] = value;
            }
        }

        return filters;
    }

    private Dictionary<string, string?> CurrentRouteValues() => new(StringComparer.Ordinal)
    {
        ["logFile"] = LogFile,
        ["level"] = Level,
        ["q"] = Q,
        ["requestId"] = RequestId,
        ["sessionId"] = SessionId,
        ["traceId"] = TraceId,
        ["spanId"] = SpanId,
        ["connectionId"] = ConnectionId,
        ["actionId"] = ActionId,
        ["actionName"] = ActionName,
        ["requestPath"] = RequestPath
    };

    private string? PageValue(string queryName) => queryName switch
    {
        "requestId" => RequestId,
        "sessionId" => SessionId,
        _ => FilterValue(queryName)
    };

    private string? FilterValue(string queryName) => queryName switch
    {
        "traceId" => TraceId,
        "spanId" => SpanId,
        "connectionId" => ConnectionId,
        "actionId" => ActionId,
        "actionName" => ActionName,
        "requestPath" => RequestPath,
        _ => null
    };

    private static void AddActiveFilter(List<ActiveLogFilter> filters, string label, string? value, string queryName)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            filters.Add(new ActiveLogFilter(label, value, queryName));
        }
    }

    private static Dictionary<string, string> WithoutBlanks(Dictionary<string, string?> values)
    {
        Dictionary<string, string> route = new(StringComparer.Ordinal);

        foreach (KeyValuePair<string, string?> pair in values)
        {
            if (pair.Value is string value && !string.IsNullOrWhiteSpace(value))
            {
                route[pair.Key] = value;
            }
        }

        return route;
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
