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

/// <summary>
/// Drives log browsing, filtering, and export actions for the operational logs page.
/// </summary>
public class LogsModel : PageModel
{
    private static readonly string[] levels = ["All", .. Enum.GetNames<LogSeverity>()];

    private readonly ILogViewerService logViewerService;
    private readonly string? repositoryRoot;
    private readonly string logDirectory;
    private readonly long MaxFolderKb;
    private readonly long MaxFileKb;

    /// <summary>
    /// Initializes a new instance of the <see cref="LogsModel"/> class.
    /// </summary>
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

    /// <summary>
    /// Gets the splunkweburl produced by this logs page model.
    /// </summary>
    public string? SplunkWebUrl { get; }

    /// <summary>
    /// Reads web url.
    /// </summary>
    /// <param name="value">The value value.</param>
    /// <returns>The operation result.</returns>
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

    /// <summary>
    /// Gets the max file size label.
    /// </summary>
    public string MaxFileSizeLabel => FormatKilobytes(this.MaxFileKb);

    /// <summary>
    /// Gets the max folder size label.
    /// </summary>
    public string MaxFolderSizeLabel => FormatKilobytes(this.MaxFolderKb);

    /// <summary>
    /// Formats kilobytes.
    /// </summary>
    /// <param name="kilobytes">The kilobytes value.</param>
    /// <returns>The operation result.</returns>
    private static string FormatKilobytes(long kilobytes)
    {
        const long kilobytesPerMegabyte = 1024;

        if (kilobytes > 0 && kilobytes % kilobytesPerMegabyte == 0)
        {
            return $"{kilobytes / kilobytesPerMegabyte} MB";
        }

        return $"{kilobytes} KB";
    }

    /// <summary>
    /// Gets or sets the logfile used by this logs page model.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    [Display(Name = "Log file")]
    public string? LogFile { get; set; }

    /// <summary>
    /// Gets or sets the level used by this logs page model.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string Level { get; set; } = "All";

    /// <summary>
    /// Gets or sets the request ID used by this logs page model.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? RequestId { get; set; }

    /// <summary>
    /// Gets or sets the session ID used by this logs page model.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? SessionId { get; set; }

    /// <summary>
    /// Gets or sets the trace ID used by this logs page model.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? TraceId { get; set; }

    /// <summary>
    /// Gets or sets the span ID used by this logs page model.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? SpanId { get; set; }

    /// <summary>
    /// Gets or sets the connection ID used by this logs page model.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? ConnectionId { get; set; }

    /// <summary>
    /// Gets or sets the action ID used by this logs page model.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? ActionId { get; set; }

    /// <summary>
    /// Gets or sets the action name used by this logs page model.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? ActionName { get; set; }

    /// <summary>
    /// Gets or sets the request path used by this logs page model.
    /// </summary>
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

    /// <summary>
    /// Gets or sets the q used by this logs page model.
    /// </summary>
    [BindProperty(SupportsGet = true, Name = "q")]
    [Display(Name = "Search")]
    public string? Q { get; set; }

    /// <summary>
    /// Gets or sets the logfiles used by this logs page model.
    /// </summary>
    public IReadOnlyList<LogFileDto> LogFiles { get; private set; } = [];

    /// <summary>
    /// Gets or sets the entries used by this logs page model.
    /// </summary>
    public IReadOnlyList<LogEntryDto> Entries { get; private set; } = [];

    /// <summary>
    /// Gets the file options.
    /// </summary>
    public IEnumerable<SelectListItem> FileOptions =>
        LogFiles.Select(file => new SelectListItem(file.FileName, file.FileName));

    /// <summary>
    /// Gets the level options.
    /// </summary>
    public IEnumerable<SelectListItem> LevelOptions =>
        levels.Select(level => new SelectListItem(level, level, level == Level));

    /// <summary>
    /// Handles HTTP GET requests for this page model.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token value.</param>
    /// <returns>A task that completes when the operation finishes.</returns>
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

    /// <summary>     /// Executes log route with.     /// </summary>
    public Dictionary<string, string> LogRouteWith(string key, string? value)
    {
        Dictionary<string, string?> values = CurrentRouteValues();
        values[key] = value;
        return WithoutBlanks(values);
    }

    /// <summary>
    /// Executes filter for extra.
    /// </summary>
    /// <param name="extraKey">The extra key value.</param>
    /// <returns>The operation result.</returns>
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

    /// <summary>     /// Executes extra filters.     /// </summary>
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

    /// <summary>
    /// Executes currentroutevalues.
    /// </summary>
    /// <returns>The computed result.</returns>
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

    /// <summary>
    /// Executes pagevalue.
    /// </summary>
    /// <param name="query name">The query name value.</param>
    /// <returns>The computed result.</returns>
    private string? PageValue(string queryName) => queryName switch
    {
        "requestId" => RequestId,
        "sessionId" => SessionId,
        _ => FilterValue(queryName)
    };

    /// <summary>
    /// Executes filtervalue.
    /// </summary>
    /// <param name="query name">The query name value.</param>
    /// <returns>The computed result.</returns>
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

    /// <summary>
    /// Adds active filter.
    /// </summary>
    /// <param name="filters">The filters value.</param>
    /// <param name="label">The label value.</param>
    /// <param name="value">The value value.</param>
    /// <param name="queryName">The query name value.</param>
    private static void AddActiveFilter(List<ActiveLogFilter> filters, string label, string? value, string queryName)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            filters.Add(new ActiveLogFilter(label, value, queryName));
        }
    }

    /// <summary>     /// Executes without blanks.     /// </summary>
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

    /// <summary>
    /// Handles HTTP GET requests for this page model.
    /// </summary>
    /// <param name="logFile">The log file value.</param>
    /// <returns>The operation result.</returns>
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

    /// <summary>     /// Handles HTTP GET requests for this page model.     /// </summary>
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

    /// <summary>
    /// Executes source url.
    /// </summary>
    /// <param name="entry">The entry value.</param>
    /// <returns>The operation result.</returns>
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
