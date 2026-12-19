using App.Application.Abstractions;
using App.Infrastructure.Data;
using App.Infrastructure.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace App.Infrastructure;

/// <summary>
/// Registers infrastructure services, data access, and filesystem-backed options required by the host.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds infrastructure.
    /// </summary>
    /// <param name="services">The services supplied to the operation.</param>
    /// <param name="configuration">The configuration supplied to the operation.</param>
    /// <param name="contentRootPath">Application content root path used to resolve relative files.</param>
    /// <returns>The value produced by the operation.</returns>
    public static IServiceCollection AddInfrastructure(
                                                       this IServiceCollection services,
                                                       IConfiguration configuration,
                                                       string contentRootPath)
    {
        services.Configure<LogFileOptions>(configuration.GetSection(LogFileOptions.SectionName));                       // {NOTE} unfiled/8qMRYq18cHTkDWhs2GB6DH.md {EDIT} {DELETE}

        services.PostConfigure<LogFileOptions>(options =>
        {
            if (!Path.IsPathRooted(options.Directory))
            {
                options.Directory = Path.GetFullPath(Path.Combine(contentRootPath, options.Directory));
            }
        });

        services.Configure<SqlFileOptions>(configuration.GetSection(SqlFileOptions.SectionName));

        services.PostConfigure<SqlFileOptions>(options =>
        {
            if (!Path.IsPathRooted(options.Directory))
            {
                options.Directory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, options.Directory));
            }
        });

        services.AddSingleton<ISqlScriptReader, FileSqlScriptReader>();
        services.AddDatabaseStores(configuration);

        services.AddScoped<IHealthRepository, HealthRepository>();
        services.AddScoped<IRateRepository, RateRepository>();

        services.AddSingleton<ILogReader, JsonLogReader>();

        return services;
    }
}
