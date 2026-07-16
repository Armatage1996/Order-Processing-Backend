namespace Inventory.Application.Features.ReleaseInventory;

public enum ReleaseInventoryStatus
{
    Succeeded,
    NotFound,
    ReservationConflict,
    InsufficientReservedInventory,
    ConcurrencyConflict
}
