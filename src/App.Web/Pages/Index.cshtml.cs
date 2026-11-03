using Microsoft.AspNetCore.Mvc.RazorPages;
using App.Application.Health;
using App.Domain;
using App.Web.Logging;

namespace App.Web.Pages;

/// <summary>
/// Backs the home page by loading and exposing current database health status.
/// </summary>
public class IndexModel : PageModel
{
    private readonly IHealthService healthService;
    private readonly ISplunkHealthCheck splunkHealthCheck;

    /// <summary>
    /// Initializes a new instance of the <see cref="IndexModel"/> class.
    /// </summary>
    public IndexModel(IHealthService healthService, ISplunkHealthCheck splunkHealthCheck)
    {
        this.healthService = healthService;
        this.splunkHealthCheck = splunkHealthCheck;
    }

    /// <summary>
    /// Gets or sets the healthchecks used by this index page model used for page input and rendering state.
    /// </summary>
    public IReadOnlyList<DatabaseHealth> HealthChecks { get; private set; } = [];

    /// <summary>
    /// Gets the all reachable exposed to the Razor page.
    /// </summary>
    public bool AllReachable => HealthChecks.Count > 0 && HealthChecks.All(health => health.IsReachable);

    /// <summary>
    /// Gets the Splunk collector status shown below the database checks.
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
        _ => "Disabled"
    };

    /// <summary>
    /// Gets the Bootstrap alert class for the Splunk status.
    /// </summary>
    public string SplunkAlertClass => this.Splunk.Status switch
    {
        SplunkHealthStatus.Working => "alert-success",
        SplunkHealthStatus.Error => "alert-danger",
        _ => "alert-secondary"
    };

    /// <summary>
    /// Handles HTTP GET requests for this page model.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task that completes when the operation finishes.</returns>
    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        HealthChecks = await this.healthService.GetStatusAsync(cancellationToken);
        this.Splunk = await this.splunkHealthCheck.CheckAsync(cancellationToken);
    }
}
