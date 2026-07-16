namespace Inventory.Application.Features.ReserveInventory;

public sealed record ReserveInventoryCommand(
    string ProductId,
    string ReservationId,
    int Quantity);
