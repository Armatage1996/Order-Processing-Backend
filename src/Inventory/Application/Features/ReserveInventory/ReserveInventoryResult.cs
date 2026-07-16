using Inventory.Application.Features.CheckAvailability;

namespace Inventory.Application.Features.ReserveInventory;

public sealed record ReserveInventoryResult(
    ReserveInventoryStatus Status,
    InventoryAvailabilityResult? Availability = null);
