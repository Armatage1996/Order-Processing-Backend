namespace Inventory.Application.Features.CheckAvailability;

public sealed record InventoryAvailabilityResult(
    string ProductId,
    int AvailableQuantity,
    int ReservedQuantity);
