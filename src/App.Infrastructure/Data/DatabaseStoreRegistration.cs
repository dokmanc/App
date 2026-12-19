using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace App.Infrastructure.Data;

/// <summary>
/// Registers keyed database connection factories from configuration and validates required provider settings.
/// </summary>
internal static class DatabaseStoreRegistration
{
    /// <summary>
    /// The section name.
    /// </summary>
    public const string SectionName = "Databases";

    /// <summary>
    /// Adds database stores.
    /// </summary>
    /// <param name="services">The services supplied to the operation.</param>
    /// <param name="configuration">The configuration supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
    public static IServiceCollection AddDatabaseStores(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        IConfigurationSection section = configuration.GetSection(SectionName);
        List<string> storeNames = [];

        foreach (IConfigurationSection store in section.GetChildren())
        {
            string storeName = store.Key;
            bool enabled = store.GetValue("Enabled", true);

            if (!enabled)
            {
                continue;
            }

            string provider = store["Provider"] ?? string.Empty;
            string? connectionString = store["ConnectionString"];

            storeNames.Add(storeName);

            services.AddKeyedSingleton<IDbConnectionFactory>(
                serviceKey: storeName,
                (serviceProvider, _) =>
                    CreateFactory(
                        storeName,
                        provider,
                        connectionString,
                        serviceProvider));                                                          // {NOTE} unfiled/rpyLABB5dBdCUyXWZywBhf.md {EDIT} {DELETE}
        }

        services.AddSingleton<IReadOnlyList<IDbConnectionFactory>>(serviceProvider =>
            storeNames
                .Select(name => serviceProvider.GetRequiredKeyedService<IDbConnectionFactory>(name))
                .ToList());

        return services;
    }

    /// <summary>
    /// Creates factory.
    /// </summary>
    /// <param name="storeName">The store name supplied to the operation.</param>
    /// <param name="provider">The provider supplied to the operation.</param>
    /// <param name="connectionString">The connection string supplied to the operation.</param>
    /// <param name="serviceProvider">The service provider supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
    private static IDbConnectionFactory CreateFactory(
        string storeName,
        string provider,
        string? connectionString,
        IServiceProvider serviceProvider)
    {
        ILoggerFactory loggerFactory = serviceProvider.GetRequiredService<ILoggerFactory>();

        return provider switch
        {
            DatabaseProviders.Oracle => new OracleConnectionFactory(storeName, connectionString, loggerFactory),
            DatabaseProviders.SqlClient => new SqlServerConnectionFactory(storeName, connectionString, loggerFactory),
            _ => throw new InvalidOperationException(
                $"Unknown database provider '{provider}' for store '{storeName}'."),
        };
    }
}
