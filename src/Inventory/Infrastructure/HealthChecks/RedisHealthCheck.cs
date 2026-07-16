using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Inventory.Infrastructure.HealthChecks;

public sealed class RedisHealthCheck : IHealthCheck
{
    private const string HealthCheckKey = "health-check";

    private readonly IDistributedCache _cache;

    public RedisHealthCheck(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Reading a harmless key proves that Redis can accept commands.
            await _cache.GetAsync(HealthCheckKey, cancellationToken);
            return HealthCheckResult.Healthy("Redis is available.");
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy(
                "Redis is unavailable.",
                exception);
        }
    }
}
