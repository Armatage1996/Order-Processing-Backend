namespace Inventory.Domain.InventoryItems;

public sealed class InventoryReservation
{
    private InventoryReservation()
    {
    }

    public InventoryReservation(string id, string productId, int quantity)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A reservation ID is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(productId)) throw new ArgumentException("A product ID is required.", nameof(productId));
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));

        Id = id.Trim();
        ProductId = productId.Trim();
        Quantity = quantity;
    }

    public string Id { get; private set; } = string.Empty;
    public string ProductId { get; private set; } = string.Empty;
    public int Quantity { get; private set; }
    public bool IsReleased { get; private set; }

    public void MarkReleased() => IsReleased = true;
}
