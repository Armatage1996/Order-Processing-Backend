using Inventory.Infrastructure.HealthChecks;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace OrderProcessing.IntegrationTests;

public sealed class RedisHealthCheckTests
{
    [Fact]
    public async Task CheckHealthAsync_WhenRedisFails_ReturnsUnhealthy()
    {
        var healthCheck = new RedisHealthCheck(
            new UnavailableDistributedCache());

        var result = await healthCheck.CheckHealthAsync(
            new HealthCheckContext());

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
    }

    private sealed class UnavailableDistributedCache : IDistributedCache
    {
        public byte[]? Get(string key)
        {
            throw new InvalidOperationException("Redis is unavailable.");
        }

        public Task<byte[]?> GetAsync(
            string key,
            CancellationToken token = default)
        {
            throw new InvalidOperationException("Redis is unavailable.");
        }

        public void Refresh(string key)
        {
            throw new NotSupportedException();
        }

        public Task RefreshAsync(
            string key,
            CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public void Remove(string key)
        {
            throw new NotSupportedException();
        }

        public Task RemoveAsync(
            string key,
            CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public void Set(
            string key,
            byte[] value,
            DistributedCacheEntryOptions options)
        {
            throw new NotSupportedException();
        }

        public Task SetAsync(
            string key,
            byte[] value,
            DistributedCacheEntryOptions options,
            CancellationToken token = default)
        {
            throw new NotSupportedException();
        }
    }
}
