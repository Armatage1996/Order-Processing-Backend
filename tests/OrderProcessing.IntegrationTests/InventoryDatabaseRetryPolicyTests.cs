using Inventory.Application.Abstractions.Persistence;
using Inventory.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;

namespace OrderProcessing.IntegrationTests;

public sealed class InventoryDatabaseRetryPolicyTests
{
    private readonly InventoryDatabaseRetryPolicy _retryPolicy = new(
        NullLogger<InventoryDatabaseRetryPolicy>.Instance);

    [Fact]
    public async Task ExecuteAsync_WhenDatabaseIsBusy_RetriesAndReturnsResult()
    {
        var attemptCount = 0;

        var result = await _retryPolicy.ExecuteAsync<int>(_ =>
        {
            attemptCount++;

            if (attemptCount < 3)
            {
                throw new SqliteException("Database is busy.", 5);
            }

            return Task.FromResult(42);
        });

        Assert.Equal(42, result);
        Assert.Equal(3, attemptCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenRetriesAreUsed_ReturnsDatabaseUnavailable()
    {
        var attemptCount = 0;

        await Assert.ThrowsAsync<DatabaseUnavailableException>(() =>
            _retryPolicy.ExecuteAsync<int>(_ =>
            {
                attemptCount++;
                throw new SqliteException("Database is locked.", 6);
            }));

        Assert.Equal(3, attemptCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenDatabaseCannotOpen_DoesNotRetry()
    {
        var attemptCount = 0;

        await Assert.ThrowsAsync<DatabaseUnavailableException>(() =>
            _retryPolicy.ExecuteAsync<int>(_ =>
            {
                attemptCount++;
                throw new SqliteException("Database cannot open.", 14);
            }));

        Assert.Equal(1, attemptCount);
    }
}
