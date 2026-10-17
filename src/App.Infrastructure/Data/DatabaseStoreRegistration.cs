using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace App.Infrastructure.Data;

internal static class DatabaseStoreRegistration
{
    public const string SectionName = "Databases";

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
