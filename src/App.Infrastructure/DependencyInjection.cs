using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RazorApp.Application.Abstractions;
using RazorApp.Infrastructure.Data;
using RazorApp.Infrastructure.Logging;

namespace RazorApp.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services,
                                                       IConfiguration configuration,
                                                       string contentRootPath)
    {
        services.Configure<LogFileOptions>(configuration.GetSection(LogFileOptions.SectionName));

        services.PostConfigure<LogFileOptions>(options =>
        {
            if (!Path.IsPathRooted(options.Directory))
            {
                options.Directory = Path.GetFullPath(Path.Combine(contentRootPath, options.Directory));
            }
        });

        services.AddSingleton<IDbConnectionFactory, OracleConnectionFactory>();
        
        services.AddScoped<IHealthRepository, HealthRepository2>();
        services.AddScoped<IRateRepository, RateRepository>();
        
        services.AddSingleton<ILogReader, CsvLogReader>();

        return services;
    }
}
