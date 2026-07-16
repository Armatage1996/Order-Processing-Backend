using Inventory.Application.Abstractions.Caching;
using Inventory.Application.Abstractions.Persistence;
using Inventory.Application.Features.CheckAvailability;

namespace Inventory.Application.Features.ReleaseInventory;

public sealed class ReleaseInventoryHandler
{
    private const int MaxSaveAttempts = 3;

    private readonly IInventoryRepository _inventoryRepository;
    private readonly IInventoryAvailabilityCache _availabilityCache;

    public ReleaseInventoryHandler(
        IInventoryRepository inventoryRepository,
        IInventoryAvailabilityCache availabilityCache)
    {
        _inventoryRepository = inventoryRepository;
        _availabilityCache = availabilityCache;
    }

    public async Task<ReleaseInventoryResult> HandleAsync(
        ReleaseInventoryCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.ProductId))
        {
            throw new ArgumentException(
                "A product ID is required.",
                nameof(command));
        }

        if (command.Quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(command),
                "The quantity must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(command.ReservationId))
        {
            throw new ArgumentException("A reservation ID is required.", nameof(command));
        }

        var productId = command.ProductId.Trim();

        // A failed save means the stock changed, so load it again and retry.
        for (var attempt = 1; attempt <= MaxSaveAttempts; attempt++)
        {
            var reservation = await _inventoryRepository.GetReservationForUpdateAsync(
                command.ReservationId,
                cancellationToken);
            var inventoryItem = await _inventoryRepository.GetForUpdateAsync(
                productId,
                cancellationToken);

            if (inventoryItem is null)
            {
                return new ReleaseInventoryResult(
                    ReleaseInventoryStatus.NotFound);
            }

            if (reservation is null
                || reservation.ProductId != productId
                || reservation.Quantity != command.Quantity)
            {
                return new ReleaseInventoryResult(ReleaseInventoryStatus.ReservationConflict);
            }

            if (reservation.IsReleased)
            {
                return new ReleaseInventoryResult(
                    ReleaseInventoryStatus.Succeeded,
                    new InventoryAvailabilityResult(productId, inventoryItem.AvailableQuantity, inventoryItem.ReservedQuantity));
            }

            if (!inventoryItem.TryRelease(command.Quantity))
            {
                return new ReleaseInventoryResult(
                    ReleaseInventoryStatus.InsufficientReservedInventory);
            }
            reservation.MarkReleased();

            if (!await _inventoryRepository.TrySaveChangesAsync(cancellationToken))
            {
                continue;
            }

            await _availabilityCache.RemoveAsync(productId, cancellationToken);

            return new ReleaseInventoryResult(
                ReleaseInventoryStatus.Succeeded,
                new InventoryAvailabilityResult(
                    inventoryItem.ProductId,
                    inventoryItem.AvailableQuantity,
                    inventoryItem.ReservedQuantity));
        }

        return new ReleaseInventoryResult(
            ReleaseInventoryStatus.ConcurrencyConflict);
    }
}
