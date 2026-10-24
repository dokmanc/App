using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace App.Infrastructure.Data;

/// <summary>
/// Registers keyed database connection factories from configuration and validates required provider settings.
/// </summary>
internal static class DatabaseStoreRegistration
{
    public const string SectionName = "Databases";

    /// <summary>
    /// Adds database stores.
    /// </summary>
    /// <param name="services">The services value.</param>
    /// <param name="configuration">The configuration value.</param>
    /// <returns>The operation result.</returns>
    public static IServiceCollection AddDatabaseStores(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        IConfigurationSection section = configuration.GetSection(SectionName);
        List<string> storeNames = new();

        foreach (IConfigurationSection store in section.GetChildren())
        {
            string storeName = store.Key;
            string provider = store["Provider"] ?? string.Empty;
            string? connectionString = store["ConnectionString"];

            storeNames.Add(storeName);
            services.AddKeyedSingleton<IDbConnectionFactory>(
                storeName,
                (sp, _) => CreateFactory(storeName, provider, connectionString, sp));
        }

        services.AddSingleton<IReadOnlyList<IDbConnectionFactory>>(sp =>
            storeNames
                .Select(name => sp.GetRequiredKeyedService<IDbConnectionFactory>(name))
                .ToList());

        return services;
    }

    /// <summary>
    /// Creates factory.
    /// </summary>
    /// <param name="storeName">The store name value.</param>
    /// <param name="provider">The provider value.</param>
    /// <param name="connectionString">The connection string value.</param>
    /// <param name="services">The services value.</param>
    /// <returns>The operation result.</returns>
    private static IDbConnectionFactory CreateFactory(
        string storeName,
        string provider,
        string? connectionString,
        IServiceProvider services)
    {
        ILoggerFactory loggerFactory = services.GetRequiredService<ILoggerFactory>();

        return provider switch
        {
            DatabaseProviders.Oracle => new OracleConnectionFactory(storeName, connectionString, loggerFactory),
            DatabaseProviders.SqlClient => new SqlServerConnectionFactory(storeName, connectionString, loggerFactory),
            _ => throw new InvalidOperationException(
                $"Unknown database provider '{provider}' for store '{storeName}'.")
        };
    }
}
