using Inventory.Domain.InventoryItems;

namespace Inventory.Application.Abstractions.Persistence;

public interface IInventoryRepository
{
    Task<InventoryItem?> GetByProductIdAsync(
        string productId,
        CancellationToken cancellationToken = default);

    Task<InventoryItem?> GetForUpdateAsync(
        string productId,
        CancellationToken cancellationToken = default);

    Task<InventoryReservation?> GetReservationForUpdateAsync(
        string reservationId,
        CancellationToken cancellationToken = default);

    void AddReservation(InventoryReservation reservation);

    Task<bool> TrySaveChangesAsync(
        CancellationToken cancellationToken = default);
}
