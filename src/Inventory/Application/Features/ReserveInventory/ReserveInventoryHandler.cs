using Inventory.Application.Abstractions.Caching;
using Inventory.Application.Abstractions.Persistence;
using Inventory.Application.Features.CheckAvailability;
using Inventory.Domain.InventoryItems;

namespace Inventory.Application.Features.ReserveInventory;

public sealed class ReserveInventoryHandler
{
    private const int MaxSaveAttempts = 3;

    private readonly IInventoryRepository _inventoryRepository;
    private readonly IInventoryAvailabilityCache _availabilityCache;

    public ReserveInventoryHandler(
        IInventoryRepository inventoryRepository,
        IInventoryAvailabilityCache availabilityCache)
    {
        _inventoryRepository = inventoryRepository;
        _availabilityCache = availabilityCache;
    }

    public async Task<ReserveInventoryResult> HandleAsync(
        ReserveInventoryCommand command,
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
            var existingReservation = await _inventoryRepository.GetReservationForUpdateAsync(
                command.ReservationId,
                cancellationToken);
            var inventoryItem = await _inventoryRepository.GetForUpdateAsync(
                productId,
                cancellationToken);

            if (inventoryItem is null)
            {
                return new ReserveInventoryResult(
                    ReserveInventoryStatus.NotFound);
            }

            if (existingReservation is not null)
            {
                if (existingReservation.ProductId != productId
                    || existingReservation.Quantity != command.Quantity
                    || existingReservation.IsReleased)
                {
                    return new ReserveInventoryResult(ReserveInventoryStatus.ReservationConflict);
                }

                return new ReserveInventoryResult(
                    ReserveInventoryStatus.Succeeded,
                    new InventoryAvailabilityResult(productId, inventoryItem.AvailableQuantity, inventoryItem.ReservedQuantity));
            }

            if (!inventoryItem.TryReserve(command.Quantity))
            {
                return new ReserveInventoryResult(
                    ReserveInventoryStatus.InsufficientInventory);
            }
            _inventoryRepository.AddReservation(
                new InventoryReservation(
                    command.ReservationId,
                    productId,
                    command.Quantity));

            if (!await _inventoryRepository.TrySaveChangesAsync(cancellationToken))
            {
                continue;
            }

            await _availabilityCache.RemoveAsync(productId, cancellationToken);

            return new ReserveInventoryResult(
                ReserveInventoryStatus.Succeeded,
                new InventoryAvailabilityResult(
                    inventoryItem.ProductId,
                    inventoryItem.AvailableQuantity,
                    inventoryItem.ReservedQuantity));
        }

        return new ReserveInventoryResult(
            ReserveInventoryStatus.ConcurrencyConflict);
    }
}
