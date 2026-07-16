using Inventory.Application.Features.ReleaseInventory;
using Inventory.Domain.InventoryItems;
using Inventory.UnitTests.TestDoubles;

namespace Inventory.UnitTests;

public sealed class ReleaseInventoryHandlerTests
{
    [Fact]
    public async Task HandleAsync_WhenStockIsReserved_ReleasesInventory()
    {
        var inventoryItem = new InventoryItem("product-001", 6, 4);
        var repository = new StubInventoryRepository(inventoryItem);
        repository.AddReservation(new InventoryReservation("reservation-1", "product-001", 3));
        var cache = new StubInventoryAvailabilityCache();
        var handler = new ReleaseInventoryHandler(repository, cache);

        var result = await handler.HandleAsync(
            new ReleaseInventoryCommand("product-001", "reservation-1", 3));

        Assert.Equal(ReleaseInventoryStatus.Succeeded, result.Status);
        Assert.NotNull(result.Availability);
        Assert.Equal(9, result.Availability.AvailableQuantity);
        Assert.Equal(1, result.Availability.ReservedQuantity);
        Assert.Equal(1, repository.SaveCallCount);
        Assert.Equal(1, cache.RemoveCallCount);
    }

    [Fact]
    public async Task HandleAsync_WhenReservedStockIsTooLow_ReturnsConflict()
    {
        var inventoryItem = new InventoryItem("product-001", 8, 2);
        var repository = new StubInventoryRepository(inventoryItem);
        repository.AddReservation(new InventoryReservation("reservation-2", "product-001", 3));
        var cache = new StubInventoryAvailabilityCache();
        var handler = new ReleaseInventoryHandler(repository, cache);

        var result = await handler.HandleAsync(
            new ReleaseInventoryCommand("product-001", "reservation-2", 3));

        Assert.Equal(
            ReleaseInventoryStatus.InsufficientReservedInventory,
            result.Status);
        Assert.Equal(0, repository.SaveCallCount);
        Assert.Equal(0, cache.RemoveCallCount);
    }
}
