namespace Inventory.Application.Features.ReserveInventory;

public enum ReserveInventoryStatus
{
    Succeeded,
    NotFound,
    InsufficientInventory,
    ReservationConflict,
    ConcurrencyConflict
}
