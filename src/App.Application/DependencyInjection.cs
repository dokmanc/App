using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using App.Application.Health;
using App.Application.Logs;
using App.Application.Rates;

namespace App.Application;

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
