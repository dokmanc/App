using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RazorApp.Application.Health;
using RazorApp.Application.Logs;
using RazorApp.Application.Rates;

namespace RazorApp.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IHealthService, HealthService>();
        services.AddScoped<ILogViewerService, LogViewerService>();
        services.AddScoped<IRateService, RateService>();
        return services;
    }
}
