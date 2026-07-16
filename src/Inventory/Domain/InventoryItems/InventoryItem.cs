namespace Inventory.Domain.InventoryItems;

public sealed class InventoryItem
{
    private InventoryItem()
    {
    }

    public InventoryItem(
        string productId,
        int availableQuantity,
        int reservedQuantity = 0)
    {
        if (string.IsNullOrWhiteSpace(productId))
        {
            throw new ArgumentException("A product ID is required.", nameof(productId));
        }

        if (availableQuantity < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(availableQuantity),
                "Available quantity cannot be negative.");
        }

        if (reservedQuantity < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(reservedQuantity),
                "Reserved quantity cannot be negative.");
        }

        ProductId = productId.Trim();
        AvailableQuantity = availableQuantity;
        ReservedQuantity = reservedQuantity;
        Version = 1;
    }

    public string ProductId { get; private set; } = string.Empty;

    public int AvailableQuantity { get; private set; }

    public int ReservedQuantity { get; private set; }

    // EF checks this when two requests try to change the same stock.
    public int Version { get; private set; }

    public bool TryReserve(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "The quantity must be greater than zero.");
        }

        if (AvailableQuantity < quantity)
        {
            return false;
        }

        AvailableQuantity -= quantity;
        ReservedQuantity += quantity;
        Version++;

        return true;
    }

    public bool TryRelease(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "The quantity must be greater than zero.");
        }

        if (ReservedQuantity < quantity)
        {
            return false;
        }

        ReservedQuantity -= quantity;
        AvailableQuantity += quantity;
        Version++;

        return true;
    }
}
