using Microsoft.AspNetCore.Mvc.RazorPages;
using App.Application.Health;
using App.Domain;

namespace App.Web.Pages;

/// <summary>
/// Backs the home page by loading and exposing current database health status.
/// </summary>
public class IndexModel : PageModel
{
    private readonly IHealthService healthService;

    /// <summary>
    /// Initializes a new instance of the <see cref="IndexModel"/> class.
    /// </summary>
    public IndexModel(IHealthService healthService)
    {
        this.healthService = healthService;
    }

    /// <summary>
    /// Gets or sets the healthchecks used by this index page model.
    /// </summary>
    public IReadOnlyList<DatabaseHealth> HealthChecks { get; private set; } = [];

    /// <summary>
    /// Gets the all reachable.
    /// </summary>
    public bool AllReachable => HealthChecks.Count > 0 && HealthChecks.All(health => health.IsReachable);

    /// <summary>
    /// Handles HTTP GET requests for this page model.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token value.</param>
    /// <returns>A task that completes when the operation finishes.</returns>
    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        HealthChecks = await this.healthService.GetStatusAsync(cancellationToken);
    }
}
