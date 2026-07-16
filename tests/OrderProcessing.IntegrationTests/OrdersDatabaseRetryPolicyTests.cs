using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Orders.Application.Abstractions;
using Orders.Infrastructure.Persistence;

namespace OrderProcessing.IntegrationTests;

public sealed class OrdersDatabaseRetryPolicyTests
{
    private readonly OrdersDatabaseRetryPolicy _policy = new(
        NullLogger<OrdersDatabaseRetryPolicy>.Instance);

    [Fact]
    public async Task ExecuteAsync_WhenDatabaseIsBusy_RetriesTwice()
    {
        var attempts = 0;

        var result = await _policy.ExecuteAsync<int>(_ =>
        {
            attempts++;
            if (attempts < 3) throw new SqliteException("Database is busy.", 5);
            return Task.FromResult(42);
        });

        Assert.Equal(42, result);
        Assert.Equal(3, attempts);
    }

    [Fact]
    public async Task ExecuteAsync_WhenDatabaseCannotOpen_ReturnsUnavailable()
    {
        await Assert.ThrowsAsync<OrdersDatabaseUnavailableException>(() =>
            _policy.ExecuteAsync<int>(_ =>
                throw new SqliteException("Database cannot open.", 14)));
    }
}
