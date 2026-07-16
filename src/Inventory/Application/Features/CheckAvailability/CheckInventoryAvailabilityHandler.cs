using Inventory.Application.Abstractions.Caching;
using Inventory.Application.Abstractions.Persistence;

namespace Inventory.Application.Features.CheckAvailability;

public sealed class CheckInventoryAvailabilityHandler
{
    private readonly IInventoryRepository _inventoryRepository;
    private readonly IInventoryAvailabilityCache _availabilityCache;

    public CheckInventoryAvailabilityHandler(
        IInventoryRepository inventoryRepository,
        IInventoryAvailabilityCache availabilityCache)
    {
        _inventoryRepository = inventoryRepository;
        _availabilityCache = availabilityCache;
    }

    public async Task<InventoryAvailabilityResult?> HandleAsync(
        CheckInventoryAvailabilityQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (string.IsNullOrWhiteSpace(query.ProductId))
        {
            throw new ArgumentException("A product ID is required.", nameof(query));
        }

        var productId = query.ProductId.Trim();

        var cachedAvailability = await _availabilityCache.GetAsync(
            productId,
            cancellationToken);

        if (cachedAvailability is not null)
        {
            return cachedAvailability;
        }

        var inventoryItem = await _inventoryRepository.GetByProductIdAsync(
            productId,
            cancellationToken);

        if (inventoryItem is null)
        {
            return null;
        }

        var availability = new InventoryAvailabilityResult(
            inventoryItem.ProductId,
            inventoryItem.AvailableQuantity,
            inventoryItem.ReservedQuantity);

        await _availabilityCache.SetAsync(availability, cancellationToken);

        return availability;
    }
}
