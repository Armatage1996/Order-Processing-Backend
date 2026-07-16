using System.Text.Json;
using Inventory.Application.Abstractions.Caching;
using Inventory.Application.Features.CheckAvailability;
using Inventory.Infrastructure.Configuration;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Inventory.Infrastructure.Caching;

public sealed class DistributedInventoryAvailabilityCache
    : IInventoryAvailabilityCache
{
    private readonly IDistributedCache _cache;
    private readonly InventoryCacheOptions _options;
    private readonly ILogger<DistributedInventoryAvailabilityCache> _logger;

    public DistributedInventoryAvailabilityCache(
        IDistributedCache cache,
        IOptions<InventoryCacheOptions> options,
        ILogger<DistributedInventoryAvailabilityCache> logger)
    {
        _cache = cache;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<InventoryAvailabilityResult?> GetAsync(
        string productId,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = CreateCacheKey(productId);
        byte[]? cachedBytes;

        try
        {
            cachedBytes = await _cache.GetAsync(cacheKey, cancellationToken);
        }
        catch (Exception exception) when (IsRedisUnavailable(exception))
        {
            _logger.LogWarning(
                exception,
                "Redis is unavailable. Reading {ProductId} from the database instead.",
                productId);
            return null;
        }

        if (cachedBytes is null)
        {
            _logger.LogDebug("Inventory cache miss for {ProductId}", productId);
            return null;
        }

        var availability = JsonSerializer.Deserialize<InventoryAvailabilityResult>(
            cachedBytes);

        if (availability is null)
        {
            // Do not keep returning a broken cache entry.
            await _cache.RemoveAsync(cacheKey, cancellationToken);
            return null;
        }

        _logger.LogDebug("Inventory cache hit for {ProductId}", productId);
        return availability;
    }

    public async Task SetAsync(
        InventoryAvailabilityResult availability,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = CreateCacheKey(availability.ProductId);
        var cachedBytes = JsonSerializer.SerializeToUtf8Bytes(availability);

        var entryOptions = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(
                _options.AvailabilityTtlSeconds)
        };

        try
        {
            await _cache.SetAsync(
                cacheKey,
                cachedBytes,
                entryOptions,
                cancellationToken);
        }
        catch (Exception exception) when (IsRedisUnavailable(exception))
        {
            // Redis should not take the API down with it.
            _logger.LogWarning(
                exception,
                "Redis is unavailable. The result for {ProductId} was not cached.",
                availability.ProductId);
        }
    }

    public async Task RemoveAsync(
        string productId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _cache.RemoveAsync(
                CreateCacheKey(productId),
                cancellationToken);
        }
        catch (Exception exception) when (IsRedisUnavailable(exception))
        {
            // The database update has already succeeded, so just log this.
            _logger.LogWarning(
                exception,
                "Redis is unavailable. The cached result for {ProductId} was not removed.",
                productId);
        }
    }

    private static string CreateCacheKey(string productId)
    {
        return $"availability:{productId}";
    }

    private static bool IsRedisUnavailable(Exception exception)
    {
        return exception is RedisConnectionException or RedisTimeoutException;
    }
}
