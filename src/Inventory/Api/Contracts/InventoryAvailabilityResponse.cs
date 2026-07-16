namespace Inventory.Api.Contracts;

public sealed record InventoryAvailabilityResponse(
    string ProductId,
    int AvailableQuantity,
    int ReservedQuantity);
