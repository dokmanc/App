using System.ComponentModel.DataAnnotations;
using App.Application.Logging;
using App.Application.Logging.Flatten;
using App.Application.Logs;
using App.Infrastructure.Logging;
using App.Web.Logging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Options;

namespace App.Web.Pages;

/// <summary>
/// Drives log browsing, filtering, and export actions for the operational logs page.
/// </summary>
public class LogsModel : PageModel
{
    /// <summary>
    /// Query-string prefix for one Other Properties filter. The remainder of the key is the property name.
    /// </summary>
    public const string ExtraPropertyPrefix = "extra.";

    /// <summary>
    /// Initializes a new instance of the <see cref="LogsModel"/> class.
    /// </summary>
    /// <param name="logViewerService">The log viewer service supplied to the operation.</param>
    /// <param name="logFileOptions">The log file options supplied to the operation.</param>
    /// <param name="splunkOptions">The splunk options supplied to the operation.</param>
    public LogsModel(
        ILogViewerService logViewerService,
        IOptions<LogFileOptions> logFileOptions,
        IOptions<SplunkOptions> splunkOptions)
    {
        this.logViewerService = logViewerService;
        this.repositoryRoot = logFileOptions.Value.RepositoryRoot;
        this.logDirectory = logFileOptions.Value.Directory;
        this.maxFolderKb = logFileOptions.Value.MaxFolderKb;
        this.maxFileKb = logFileOptions.Value.MaxFileKb;
        this.SplunkWebUrl = NormalizeWebUrl(splunkOptions.Value.WebUrl);
    }

    /// <summary>
    /// Gets the splunk web url exposed to the Razor page.
    /// </summary>
    public string? SplunkWebUrl { get; }

    /// <summary>
    /// Gets the max file size label exposed to the Razor page.
    /// </summary>
    public string MaxFileSizeLabel => FormatKilobytes(this.maxFileKb);

    /// <summary>
    /// Gets the max folder size label exposed to the Razor page.
    /// </summary>
    public string MaxFolderSizeLabel => FormatKilobytes(this.maxFolderKb);

    /// <summary>
    /// Gets or sets the selected log file name used for page input and rendering state.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    [Display(Name = "Log file")]
    public string? LogFile { get; set; }

    /// <summary>
    /// Gets or sets the selected log severity level filter used for page input and rendering state.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    [Display(Name = "Level or Higher")]
    public string? Level { get; set; } = nameof(LogSeverity.Verbose);

    /// <summary>
    /// Gets or sets the request identifier used for correlation or filtering.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? RequestId { get; set; }

    /// <summary>
    /// Gets or sets the browser session identifier used for log correlation.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? SessionId { get; set; }

    /// <summary>
    /// Gets or sets the distributed trace identifier filter used for page input and rendering state.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? TraceId { get; set; }

    /// <summary>
    /// Gets or sets the distributed span identifier filter used for page input and rendering state.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? SpanId { get; set; }

    /// <summary>
    /// Gets or sets the server connection identifier filter used for page input and rendering state.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? ConnectionId { get; set; }

    /// <summary>
    /// Gets or sets the MVC action identifier filter used for page input and rendering state.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? ActionId { get; set; }

    /// <summary>
    /// Gets or sets the MVC action name filter used for page input and rendering state.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? ActionName { get; set; }

    /// <summary>
    /// Gets or sets the request path filter used for page input and rendering state.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? RequestPath { get; set; }

    /// <summary>
    /// Gets the Other Properties filters from the query string.
    /// Each entry is an exact match, and a later click adds another entry.
    /// </summary>
    public IReadOnlyList<KeyValuePair<string, string>> ExtraProperties => this.extraProperties;

    /// <summary>
    /// Gets the active filters.
    /// </summary>
    public IReadOnlyList<ActiveLogFilter> ActiveFilters
    {
        get
        {
            List<ActiveLogFilter> filters = [];

            foreach (Definition definition in LogPropertyFilters.Scope)
            {
                AddActiveFilter(filters, definition.Label, PageValue(definition.QueryName), definition.QueryName);
            }

            foreach (Definition definition in LogPropertyFilters.Route)
            {
                AddActiveFilter(filters, definition.Label, PageValue(definition.QueryName), definition.QueryName);
            }

            foreach (KeyValuePair<string, string> extra in this.extraProperties)
            {
                filters.Add(new ActiveLogFilter(
                    LogPropertyFilters.DisplayName(extra.Key),
                    extra.Value,
                    ExtraPropertyPrefix + extra.Key));
            }

            return filters;
        }
    }

    /// <summary>
    /// Gets or sets the q used for page input and rendering state.
    /// </summary>
    [BindProperty(SupportsGet = true, Name = "q")]
    [Display(Name = "Search")]
    public string? Q { get; set; }

    /// <summary>
    /// Gets the <see cref="LogFiles"/> used by this logs page model used for page input and rendering state.
    /// </summary>
    public IReadOnlyList<LogFileDto> LogFiles { get; private set; } = [];

    /// <summary>
    /// Gets the entries used by this logs page model used for page input and rendering state.
    /// </summary>
    public IReadOnlyList<LogEntryDto> Entries { get; private set; } = [];

    /// <summary>
    /// Gets the file options exposed to the Razor page.
    /// </summary>
    public IEnumerable<SelectListItem> FileOptions =>
        this.LogFiles.Select(file => new SelectListItem(file.FileName, file.FileName));

    /// <summary>
    /// Handles HTTP GET requests for this page model.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task that completes when the operation finishes.</returns>
    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        this.ReadExtraProperties();
        this.LogFiles = this.logViewerService.ListLogFiles();

        if (!Enum.TryParse(this.Level, ignoreCase: true, out LogSeverity severity) || !Enum.IsDefined(severity))
        {
            this.Level = nameof(LogSeverity.Verbose);
        }
        else
        {
            this.Level = severity.ToString();
        }

        if (this.LogFiles.Count == 0)
        {
            this.LogFile = null;
            this.Entries = [];
            return;
        }

        LogFileDto? selected = this.LogFiles.FirstOrDefault(file =>
            string.Equals(file.FileName, this.LogFile, StringComparison.OrdinalIgnoreCase));

        if (selected is null)
        {
            selected = this.LogFiles[0];
            this.LogFile = selected.FileName;
        }

        this.Entries = await this.logViewerService.GetLogsAsync(
            selected.FileName,
            this.Level,
            this.RequestId,
            this.SessionId,
            this.Q,
            ExtraFilters(),
            cancellationToken);
    }

    /// <summary>
    /// Builds log-route values while overriding a single key.
    /// </summary>
    /// <returns>The result of log route with.</returns>
    /// <param name="key">Key identifying the target item.</param>
    /// <param name="value">Value to process.</param>
    public Dictionary<string, string> LogRouteWith(string key, string? value)
    {
        Dictionary<string, string?> values = CurrentRouteValues();
        values[key] = value;
        return WithoutBlanks(values);
    }

    /// <summary>
    /// Builds log-route values that add an exact match for one extra property.
    /// Filters already selected stay on the route.
    /// </summary>
    /// <param name="name">
    /// The extra property key, such as <c>message</c> or <c>timerId</c>.
    /// </param>
    /// <param name="value">
    /// The value <paramref name="name"/> must equal.
    /// </param>
    /// <returns>
    /// The route values for the log page, including every extra property filter.
    /// </returns>
    public Dictionary<string, string> LogRouteWithProperty(string name, string value)
    {
        Dictionary<string, string?> values = CurrentRouteValues();
        values[ExtraPropertyPrefix + name] = value;
        return WithoutBlanks(values);
    }

    /// <summary>
    /// Handles HTTP GET requests for this page model.
    /// </summary>
    /// <param name="logFile">Selected log file name.</param>
    /// <returns>The value produced by the operation.</returns>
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

    /// <summary>
    /// Handles HTTP GET requests for this page model.
    /// </summary>
    /// <returns>A task representing the asynchronous operation and its result.</returns>
    /// <param name="logFile">The log file supplied to the operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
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
        this.Response.ContentType = "text/csv; charset=utf-8";
        this.Response.Headers.ContentDisposition = $"attachment; filename=\"{downloadName}\"";

        await using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        await NdjsonCsvExporter.ExportAsync(stream, this.Response.Body, SerilogLogColumns.Page, cancellationToken);
        return new EmptyResult();
    }

    /// <summary>
    /// Builds a source-link URL for the log entry caller location when possible.
    /// </summary>
    /// <param name="entry">The entry supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
    public string? SourceUrl(LogEntryDto entry)
    {
        string? callerFile = entry.Caller?.File;

        if (string.IsNullOrWhiteSpace(this.repositoryRoot) ||
            string.IsNullOrWhiteSpace(callerFile) ||
            callerFile.Equals("Unknown", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        string path = callerFile.Replace('\\', '/').TrimStart('/');

        if (!path.StartsWith("src/", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        string? revision = CommitSha.IsSha(entry.Commit) ? entry.Commit : "master";
        string url = this.repositoryRoot.TrimEnd('/') + "/blob/" + revision + "/" + path;

        if (entry.Caller?.Line is { } line and > 0)
        {
            url += "#L" + line.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        return url;
    }

    private readonly ILogViewerService logViewerService;

    private readonly string? repositoryRoot;

    private readonly string logDirectory;

    private readonly long maxFolderKb;

    private readonly long maxFileKb;

    private readonly List<KeyValuePair<string, string>> extraProperties = [];

    /// <summary>
    /// Returns the standardized absolute form of an http or https URL, or null when the value is blank or not an http(s) URL.
    /// </summary>
    /// <param name="value">The URL string to validate.</param>
    /// <returns>The standardized absolute URI, or null.</returns>
    private static string? NormalizeWebUrl(string? value)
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
    /// Formats kilobytes.
    /// </summary>
    /// <param name="kilobytes">The kilobytes supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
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
    /// Adds active filter.
    /// </summary>
    /// <param name="filters">The filters supplied to the operation.</param>
    /// <param name="label">The label supplied to the operation.</param>
    /// <param name="value">Input value to evaluate or transform.</param>
    /// <param name="queryName">The query name supplied to the operation.</param>
    private static void AddActiveFilter(List<ActiveLogFilter> filters, string label, string? value, string queryName)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            filters.Add(new ActiveLogFilter(label, value, queryName));
        }
    }

    /// <summary>
    /// Creates a copy of route values excluding blank entries.
    /// </summary>
    private static Dictionary<string, string> WithoutBlanks(Dictionary<string, string?> values)
    {
        Dictionary<string, string> route = new(StringComparer.Ordinal);

        foreach (KeyValuePair<string, string?> pair in values)
        {
            if (pair.Value is { } value && !string.IsNullOrWhiteSpace(value))
            {
                route[pair.Key] = value;
            }
        }

        return route;
    }

    /// <summary>
    /// Builds additional key/value filters from supported query parameters.
    /// </summary>
    private Dictionary<string, string> ExtraFilters()
    {
        Dictionary<string, string> filters = new(StringComparer.Ordinal);

        foreach (Definition definition in LogPropertyFilters.All)
        {
            string? value = FilterValue(definition.QueryName);

            if (!string.IsNullOrWhiteSpace(value))
            {
                filters[definition.QueryName] = value;
            }
        }

        foreach (KeyValuePair<string, string> extra in this.extraProperties)
        {
            filters[extra.Key] = extra.Value;
        }

        return filters;
    }

    /// <summary>
    /// Reads Other Properties filters from query keys that start with <see cref="ExtraPropertyPrefix"/>.
    /// </summary>
    private void ReadExtraProperties()
    {
        this.extraProperties.Clear();

        foreach (string key in this.Request.Query.Keys)
        {
            if (!key.StartsWith(ExtraPropertyPrefix, StringComparison.Ordinal) || key.Length == ExtraPropertyPrefix.Length)
            {
                continue;
            }

            string name = key[ExtraPropertyPrefix.Length..];
            string value = this.Request.Query[key].ToString();

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            this.extraProperties.Add(new(name, value));
        }
    }

    /// <summary>
    /// Captures current route values so filters can be preserved across links.
    /// </summary>
    /// <returns>The value produced by this evaluation.</returns>
    private Dictionary<string, string?> CurrentRouteValues()
    {
        Dictionary<string, string?> values = new(StringComparer.Ordinal)
        {
            ["logFile"] = this.LogFile,
            ["level"] = this.Level,
            ["q"] = this.Q,
            ["requestId"] = this.RequestId,
            ["sessionId"] = this.SessionId,
            ["traceId"] = this.TraceId,
            ["spanId"] = this.SpanId,
            ["connectionId"] = this.ConnectionId,
            ["actionId"] = this.ActionId,
            ["actionName"] = this.ActionName,
            ["requestPath"] = this.RequestPath,
        };

        foreach (KeyValuePair<string, string> extra in this.extraProperties)
        {
            values[ExtraPropertyPrefix + extra.Key] = extra.Value;
        }

        return values;
    }

    /// <summary>
    /// Returns the query value for page-level filters, including request/session aliases.
    /// </summary>
    /// <param name="queryName">Query-string key to resolve.</param>
    /// <returns>The resolved query value when present; otherwise, <see langword="null"/>.</returns>
    private string? PageValue(string queryName) => queryName switch
    {
        "requestId" => this.RequestId,
        "sessionId" => this.SessionId,
        _ => FilterValue(queryName),
    };

    /// <summary>
    /// Returns the query value for supported extra-filter keys.
    /// </summary>
    /// <param name="queryName">Query-string key representing an extra-filter field.</param>
    /// <returns>The corresponding filter value when mapped; otherwise, <see langword="null"/>.</returns>
    private string? FilterValue(string queryName) => queryName switch
    {
        "traceId" => this.TraceId,
        "spanId" => this.SpanId,
        "connectionId" => this.ConnectionId,
        "actionId" => this.ActionId,
        "actionName" => this.ActionName,
        "requestPath" => this.RequestPath,
        _ => null,
    };
}
