using System.ComponentModel.DataAnnotations;
using App.Application.Health;
using App.Domain;
using App.Infrastructure.Logging;
using App.Web.Logging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace App.Web.Pages;

/// <summary>
/// Handles administrative settings, build metadata, and application health.
/// </summary>
public class AdminModel : PageModel
{
    private readonly LoggingLevelSwitch levelSwitch;

    private readonly BuildInfo buildInfo;

    private readonly IHealthService healthService;

    private readonly ISplunkHealthCheck splunkHealthCheck;

    /// <summary>
    /// Initializes a new instance of the <see cref="AdminModel"/> class.
    /// </summary>
    /// <param name="levelSwitch">The level switch supplied to the operation.</param>
    /// <param name="buildInfo">The build info supplied to the operation.</param>
    /// <param name="logFileOptions">The log file options supplied to the operation.</param>
    /// <param name="healthService">The health service supplied to the operation.</param>
    /// <param name="splunkHealthCheck">The splunk health check supplied to the operation.</param>
    public AdminModel(
        LoggingLevelSwitch levelSwitch,
        BuildInfo buildInfo,
        IOptions<LogFileOptions> logFileOptions,
        IHealthService healthService,
        ISplunkHealthCheck splunkHealthCheck)
    {
        this.levelSwitch = levelSwitch;
        this.buildInfo = buildInfo;
        this.CommitUrl = logFileOptions.Value.RepositoryRoot;
        this.healthService = healthService;
        this.splunkHealthCheck = splunkHealthCheck;
    }

    /// <summary>
    /// Gets or sets the selected log severity level filter used for page input and rendering state.
    /// </summary>
    [BindProperty]
    [Display(Name = "Minimum level")]
    [Required]
    public string Level { get; set; } = "Verbose";

    /// <summary>
    /// Gets or sets the status message displayed after page actions used for page input and rendering state.
    /// </summary>
    [TempData]
    public string? StatusMessage { get; set; }

    /// <summary>
    /// Gets the source-control commit identifier exposed to the Razor page.
    /// </summary>
    public string? Commit => this.buildInfo.Commit;

    /// <summary>
    /// Gets the timestamp of the last known build in UTC exposed to the Razor page.
    /// </summary>
    public DateTimeOffset? LastBuildUtc => this.buildInfo.LastBuildUtc;

    /// <summary>
    /// Gets the commit url.
    /// </summary>
    public string? CommitUrl
    {
        get
        {
            if (string.IsNullOrWhiteSpace(field) || !CommitSha.IsSha(this.Commit))
            {
                return null;
            }

            return field.TrimEnd('/') + "/tree/" + this.Commit;
        }
    }

    /// <summary>
    /// Gets the last build display exposed to the Razor page.
    /// </summary>
    public string? LastBuildDisplay =>
        this.LastBuildUtc is { } lastBuild
            ? LocalTimestamp.Format(lastBuild, LocalTimestamp.Seconds)
            : null;

    /// <summary>
    /// Gets the database store health checks.
    /// </summary>
    public IReadOnlyList<DatabaseHealth> HealthChecks { get; private set; } = [];

    /// <summary>
    /// Gets a value indicating whether every configured database store responded.
    /// </summary>
    public bool AllReachable => this.HealthChecks.Count > 0 && this.HealthChecks.All(health => health.IsReachable);

    /// <summary>
    /// Gets the Splunk collector status.
    /// </summary>
    public SplunkHealth Splunk { get; private set; } =
        new(SplunkHealthStatus.Disabled, DateTimeOffset.Now, "Splunk is turned off in app settings.");

    /// <summary>
    /// Gets the status word shown for Splunk.
    /// </summary>
    public string SplunkStatusLabel => this.Splunk.Status switch
    {
        SplunkHealthStatus.Working => "Working",
        SplunkHealthStatus.Error => "Error",
        _ => "Disabled",
    };

    /// <summary>
    /// Gets the Bootstrap alert class for the Splunk status.
    /// </summary>
    public string SplunkAlertClass => this.Splunk.Status switch
    {
        SplunkHealthStatus.Working => "alert-success",
        SplunkHealthStatus.Error => "alert-danger",
        _ => "alert-secondary",
    };

    /// <summary>
    /// Handles HTTP GET requests for this page model.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        this.Level = this.levelSwitch.MinimumLevel.ToString();
        await this.LoadHealthAsync(cancellationToken);
    }

    /// <summary>
    /// Handles HTTP POST requests for this page model.
    /// </summary>
    /// <returns>The value produced by the operation.</returns>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!LoggingLevelControl.TryParse(this.Level, out LogEventLevel parsed))
        {
            this.ModelState.AddModelError(nameof(this.Level), "Choose a valid log level.");
            await this.LoadHealthAsync(cancellationToken);
            return Page();
        }

        LogEventLevel previous = this.levelSwitch.MinimumLevel;
        this.levelSwitch.MinimumLevel = LogEventLevel.Warning;
        Log.Warning("Minimum log level changed from {PreviousLevel} to {Level}", previous, parsed);
        this.levelSwitch.MinimumLevel = parsed;
        this.StatusMessage = $"Minimum log level is now {parsed}. Restarting the app restores the value from configuration.";
        return RedirectToPage();
    }

    /// <summary>
    /// Handles HTTP POST requests for this page model.
    /// </summary>
    /// <returns>The value produced by the operation.</returns>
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

        this.StatusMessage = "Logged an Error event with an exception.";
        return RedirectToPage();
    }

    /// <summary>
    /// Loads database and Splunk health for the control panel.
    /// </summary>
    /// <returns>A task that completes when the operation finishes.</returns>
    private async Task LoadHealthAsync(CancellationToken cancellationToken)
    {
        this.HealthChecks = await this.healthService.GetStatusAsync(cancellationToken);
        this.Splunk = await this.splunkHealthCheck.CheckAsync(cancellationToken);
    }
}
