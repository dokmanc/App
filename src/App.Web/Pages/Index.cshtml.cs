using Microsoft.AspNetCore.Mvc.RazorPages;
using App.Application.Health;
using App.Domain;

namespace App.Web.Pages;

public class IndexModel : PageModel
{
    private readonly IHealthService healthService;

    public IndexModel(IHealthService healthService)
    {
        this.healthService = healthService;
    }

    public IReadOnlyList<DatabaseHealth> HealthChecks { get; private set; } = [];

    public bool AllReachable => HealthChecks.Count > 0 && HealthChecks.All(health => health.IsReachable);

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        HealthChecks = await this.healthService.GetStatusAsync(cancellationToken);
    }
}
