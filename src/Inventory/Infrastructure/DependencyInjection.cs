using Inventory.Application.Abstractions.Caching;
using Inventory.Application.Abstractions.Persistence;
using Inventory.Infrastructure.Caching;
using Inventory.Infrastructure.Configuration;
using Inventory.Infrastructure.HealthChecks;
using Inventory.Infrastructure.Persistence;
using Inventory.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Inventory.Infrastructure;

public static class DependencyInjection
{
    private const string InventoryDatabaseConnectionName = "InventoryDatabase";
    private const string RedisConnectionName = "Redis";

    public static IServiceCollection AddInventoryInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var inventoryConnectionString = configuration.GetConnectionString(
            InventoryDatabaseConnectionName);

        if (string.IsNullOrWhiteSpace(inventoryConnectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:InventoryDatabase is required.");
        }

        var cacheSection = configuration.GetRequiredSection(
            InventoryCacheOptions.SectionName);
        var cacheOptions = cacheSection.Get<InventoryCacheOptions>()
            ?? throw new InvalidOperationException("Caching configuration is missing.");
        var redisConnectionString = configuration.GetConnectionString(
            RedisConnectionName);

        ValidateCacheOptions(cacheOptions, redisConnectionString);

        services.AddOptions<InventoryCacheOptions>()
            .Bind(cacheSection)
            .Validate(
                options => IsValidCacheOptions(options),
                "Caching configuration is invalid.")
            .ValidateOnStart();

        if (cacheOptions.Provider.Equals("Redis", StringComparison.OrdinalIgnoreCase))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnectionString;
                options.InstanceName = "OrderProcessing:Inventory:";
            });

            services.AddHealthChecks()
                .AddCheck<RedisHealthCheck>(
                    "redis",
                    failureStatus: HealthStatus.Unhealthy,
                    tags: ["ready"]);
        }
        else
        {
            services.AddDistributedMemoryCache();
        }

        // The open connection keeps the shared in-memory database alive.
        services.AddSingleton(
            new SqliteConnection(inventoryConnectionString));

        services.AddDbContext<InventoryDbContext>(options =>
            options.UseSqlite(inventoryConnectionString));

        services.AddHealthChecks()
            .AddDbContextCheck<InventoryDbContext>(
                "inventory-database",
                failureStatus: HealthStatus.Unhealthy,
                tags: ["ready"]);

        services.AddScoped<InventoryDatabaseRetryPolicy>();
        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<IInventoryAvailabilityCache, DistributedInventoryAvailabilityCache>();

        return services;
    }

    private static void ValidateCacheOptions(
        InventoryCacheOptions options,
        string? redisConnectionString)
    {
        if (!IsValidCacheOptions(options)
            || (options.Provider.Equals("Redis", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(redisConnectionString)))
        {
            throw new InvalidOperationException(
                "Caching:Provider must be Memory or Redis, ConnectionStrings:Redis is required for Redis, and the TTL must be between 1 and 3600 seconds.");
        }
    }

    private static bool IsValidCacheOptions(InventoryCacheOptions options)
    {
        var isMemory = options.Provider.Equals(
            "Memory",
            StringComparison.OrdinalIgnoreCase);
        var isRedis = options.Provider.Equals(
            "Redis",
            StringComparison.OrdinalIgnoreCase);

        return (isMemory || isRedis)
            && options.AvailabilityTtlSeconds is >= 1 and <= 3600;
    }
}
