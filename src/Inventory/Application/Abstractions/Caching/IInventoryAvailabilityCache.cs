using Inventory.Application.Features.CheckAvailability;

namespace Inventory.Application.Abstractions.Caching;

public interface IInventoryAvailabilityCache
{
    Task<InventoryAvailabilityResult?> GetAsync(
        string productId,
        CancellationToken cancellationToken = default);

    Task SetAsync(
        InventoryAvailabilityResult availability,
        CancellationToken cancellationToken = default);

    Task RemoveAsync(
        string productId,
        CancellationToken cancellationToken = default);
}
