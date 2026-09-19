using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorApp.Application.Health;
using RazorApp.Domain;

namespace RazorApp.Web.Pages;

public class IndexModel : PageModel
{
    private readonly IHealthService _healthService;

    public IndexModel(IHealthService healthService)
    {
        _healthService = healthService;
    }

    public DatabaseHealth? Health { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Health = await _healthService.GetStatusAsync(cancellationToken);
    }
}
