using Inventory.Domain.InventoryItems;

namespace Inventory.UnitTests;

public sealed class InventoryItemTests
{
    [Fact]
    public void Constructor_WithValidValues_CreatesInventoryItem()
    {
        var inventoryItem = new InventoryItem(
            productId: " product-001 ",
            availableQuantity: 25,
            reservedQuantity: 5);

        Assert.Equal("product-001", inventoryItem.ProductId);
        Assert.Equal(25, inventoryItem.AvailableQuantity);
        Assert.Equal(5, inventoryItem.ReservedQuantity);
    }

    [Fact]
    public void Constructor_WithMissingProductId_ThrowsArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            new InventoryItem(" ", availableQuantity: 25));

        Assert.Equal("productId", exception.ParamName);
    }

    [Fact]
    public void Constructor_WithNegativeAvailableQuantity_ThrowsArgumentOutOfRangeException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new InventoryItem("product-001", availableQuantity: -1));

        Assert.Equal("availableQuantity", exception.ParamName);
    }

    [Fact]
    public void TryReserve_WhenStockIsAvailable_UpdatesTheQuantitiesAndVersion()
    {
        var inventoryItem = new InventoryItem("product-001", 10);

        var reserved = inventoryItem.TryReserve(4);

        Assert.True(reserved);
        Assert.Equal(6, inventoryItem.AvailableQuantity);
        Assert.Equal(4, inventoryItem.ReservedQuantity);
        Assert.Equal(2, inventoryItem.Version);
    }

    [Fact]
    public void TryReserve_WhenStockIsTooLow_DoesNotChangeTheItem()
    {
        var inventoryItem = new InventoryItem("product-001", 2);

        var reserved = inventoryItem.TryReserve(3);

        Assert.False(reserved);
        Assert.Equal(2, inventoryItem.AvailableQuantity);
        Assert.Equal(0, inventoryItem.ReservedQuantity);
        Assert.Equal(1, inventoryItem.Version);
    }

    [Fact]
    public void TryRelease_WhenStockIsReserved_UpdatesTheQuantitiesAndVersion()
    {
        var inventoryItem = new InventoryItem("product-001", 6, 4);

        var released = inventoryItem.TryRelease(3);

        Assert.True(released);
        Assert.Equal(9, inventoryItem.AvailableQuantity);
        Assert.Equal(1, inventoryItem.ReservedQuantity);
        Assert.Equal(2, inventoryItem.Version);
    }

    [Fact]
    public void TryRelease_WhenReservedStockIsTooLow_DoesNotChangeTheItem()
    {
        var inventoryItem = new InventoryItem("product-001", 8, 2);

        var released = inventoryItem.TryRelease(3);

        Assert.False(released);
        Assert.Equal(8, inventoryItem.AvailableQuantity);
        Assert.Equal(2, inventoryItem.ReservedQuantity);
        Assert.Equal(1, inventoryItem.Version);
    }

    [Fact]
    public void TryReserve_WithInvalidQuantity_ThrowsArgumentOutOfRangeException()
    {
        var inventoryItem = new InventoryItem("product-001", 10);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            inventoryItem.TryReserve(0));

        Assert.Equal("quantity", exception.ParamName);
    }
}
