using Inventory.Application.Features.CheckAvailability;

namespace Inventory.Application.Features.ReleaseInventory;

public sealed record ReleaseInventoryResult(
    ReleaseInventoryStatus Status,
    InventoryAvailabilityResult? Availability = null);
