using Inventory.Domain.InventoryItems;
using Inventory.Infrastructure.Persistence;
using Inventory.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace OrderProcessing.IntegrationTests;

public sealed class InventoryConcurrencyTests
{
    [Fact]
    public async Task SavingAnOldVersion_DoesNotOverwriteTheLatestInventory()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseSqlite(connection)
            .Options;

        await using (var setupContext = new InventoryDbContext(options))
        {
            await setupContext.Database.EnsureCreatedAsync();
            setupContext.InventoryItems.Add(
                new InventoryItem("concurrency-product", 10));
            await setupContext.SaveChangesAsync();
        }

        await using var firstContext = new InventoryDbContext(options);
        await using var secondContext = new InventoryDbContext(options);
        var retryPolicy = new InventoryDatabaseRetryPolicy(
            NullLogger<InventoryDatabaseRetryPolicy>.Instance);
        var firstRepository = new InventoryRepository(
            firstContext,
            retryPolicy);
        var secondRepository = new InventoryRepository(
            secondContext,
            retryPolicy);

        var firstItem = await firstRepository.GetForUpdateAsync(
            "concurrency-product");
        var secondItem = await secondRepository.GetForUpdateAsync(
            "concurrency-product");

        Assert.NotNull(firstItem);
        Assert.NotNull(secondItem);
        Assert.True(firstItem.TryReserve(4));
        Assert.True(secondItem.TryReserve(4));

        Assert.True(await firstRepository.TrySaveChangesAsync());
        Assert.False(await secondRepository.TrySaveChangesAsync());

        await using var verificationContext = new InventoryDbContext(options);
        var savedItem = await verificationContext.InventoryItems
            .SingleAsync(item => item.ProductId == "concurrency-product");

        Assert.Equal(6, savedItem.AvailableQuantity);
        Assert.Equal(4, savedItem.ReservedQuantity);
        Assert.Equal(2, savedItem.Version);
    }
}
