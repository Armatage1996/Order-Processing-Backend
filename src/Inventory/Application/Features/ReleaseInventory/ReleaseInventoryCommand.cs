namespace Inventory.Application.Features.ReleaseInventory;

public sealed record ReleaseInventoryCommand(
    string ProductId,
    string ReservationId,
    int Quantity);
