using Inventory.Application.Abstractions.Caching;
using Inventory.Application.Abstractions.Persistence;
using Inventory.Application.Features.CheckAvailability;
using Inventory.Domain.InventoryItems;
using Inventory.UnitTests.TestDoubles;

namespace Inventory.UnitTests;

public sealed class CheckInventoryAvailabilityHandlerTests
{
    [Fact]
    public async Task HandleAsync_WhenItemExists_ReturnsAvailability()
    {
        var inventoryItem = new InventoryItem(
            "product-001",
            availableQuantity: 25,
            reservedQuantity: 5);
        var repository = new StubInventoryRepository(inventoryItem);
        var cache = new StubInventoryAvailabilityCache();
        var handler = new CheckInventoryAvailabilityHandler(repository, cache);

        var result = await handler.HandleAsync(
            new CheckInventoryAvailabilityQuery("product-001"));

        Assert.NotNull(result);
        Assert.Equal("product-001", result.ProductId);
        Assert.Equal(25, result.AvailableQuantity);
        Assert.Equal(5, result.ReservedQuantity);
    }

    [Fact]
    public async Task HandleAsync_WhenItemDoesNotExist_ReturnsNull()
    {
        var repository = new StubInventoryRepository(inventoryItem: null);
        var cache = new StubInventoryAvailabilityCache();
        var handler = new CheckInventoryAvailabilityHandler(repository, cache);

        var result = await handler.HandleAsync(
            new CheckInventoryAvailabilityQuery("missing-product"));

        Assert.Null(result);
    }

    [Fact]
    public async Task HandleAsync_WhenAvailabilityIsCached_DoesNotQueryRepository()
    {
        var cachedAvailability = new InventoryAvailabilityResult(
            "product-001",
            AvailableQuantity: 25,
            ReservedQuantity: 5);
        var repository = new StubInventoryRepository(inventoryItem: null);
        var cache = new StubInventoryAvailabilityCache(cachedAvailability);
        var handler = new CheckInventoryAvailabilityHandler(repository, cache);

        var result = await handler.HandleAsync(
            new CheckInventoryAvailabilityQuery("product-001"));

        Assert.Equal(cachedAvailability, result);
        Assert.Equal(0, repository.CallCount);
    }

}
