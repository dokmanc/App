using App.Application.Health;
using App.Application.Logs;
using App.Application.Rates;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace App.Application;

/// <summary>
/// Registers application-layer services and default cross-cutting dependencies.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds application.
    /// </summary>
    /// <param name="services">The services supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IHealthService, HealthService>();
        services.AddScoped<ILogViewerService, LogViewerService>();
        services.AddScoped<IRateService, RateService>();
        return services;
    }
}
