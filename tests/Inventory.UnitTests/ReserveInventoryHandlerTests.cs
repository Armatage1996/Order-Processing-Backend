using Inventory.Application.Features.ReserveInventory;
using Inventory.Domain.InventoryItems;
using Inventory.UnitTests.TestDoubles;

namespace Inventory.UnitTests;

public sealed class ReserveInventoryHandlerTests
{
    [Fact]
    public async Task HandleAsync_WhenStockIsAvailable_ReservesInventory()
    {
        var inventoryItem = new InventoryItem("product-001", 10);
        var repository = new StubInventoryRepository(inventoryItem);
        var cache = new StubInventoryAvailabilityCache();
        var handler = new ReserveInventoryHandler(repository, cache);

        var result = await handler.HandleAsync(
            new ReserveInventoryCommand("product-001", "reservation-1", 4));

        Assert.Equal(ReserveInventoryStatus.Succeeded, result.Status);
        Assert.NotNull(result.Availability);
        Assert.Equal(6, result.Availability.AvailableQuantity);
        Assert.Equal(4, result.Availability.ReservedQuantity);
        Assert.Equal(1, repository.SaveCallCount);
        Assert.Equal(1, cache.RemoveCallCount);
    }

    [Fact]
    public async Task HandleAsync_WhenStockIsTooLow_ReturnsInsufficientInventory()
    {
        var inventoryItem = new InventoryItem("product-001", 2);
        var repository = new StubInventoryRepository(inventoryItem);
        var cache = new StubInventoryAvailabilityCache();
        var handler = new ReserveInventoryHandler(repository, cache);

        var result = await handler.HandleAsync(
            new ReserveInventoryCommand("product-001", "reservation-2", 3));

        Assert.Equal(
            ReserveInventoryStatus.InsufficientInventory,
            result.Status);
        Assert.Equal(0, repository.SaveCallCount);
        Assert.Equal(0, cache.RemoveCallCount);
    }

    [Fact]
    public async Task HandleAsync_WhenEverySaveConflicts_ReturnsConcurrencyConflict()
    {
        var inventoryItem = new InventoryItem("product-001", 10);
        var repository = new StubInventoryRepository(
            inventoryItem,
            false,
            false,
            false);
        var cache = new StubInventoryAvailabilityCache();
        var handler = new ReserveInventoryHandler(repository, cache);

        var result = await handler.HandleAsync(
            new ReserveInventoryCommand("product-001", "reservation-3", 1));

        Assert.Equal(
            ReserveInventoryStatus.ConcurrencyConflict,
            result.Status);
        Assert.Equal(3, repository.SaveCallCount);
        Assert.Equal(0, cache.RemoveCallCount);
    }
}
