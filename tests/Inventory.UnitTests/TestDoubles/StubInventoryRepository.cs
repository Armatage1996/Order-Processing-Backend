using Inventory.Application.Abstractions.Persistence;
using Inventory.Domain.InventoryItems;

namespace Inventory.UnitTests.TestDoubles;

internal sealed class StubInventoryRepository : IInventoryRepository
{
    private readonly InventoryItem? _inventoryItem;
    private readonly Queue<bool> _saveResults;
    private readonly Dictionary<string, InventoryReservation> _reservations = [];

    public StubInventoryRepository(
        InventoryItem? inventoryItem,
        params bool[] saveResults)
    {
        _inventoryItem = inventoryItem;
        _saveResults = new Queue<bool>(saveResults);
    }

    public int CallCount { get; private set; }

    public int UpdateCallCount { get; private set; }

    public int SaveCallCount { get; private set; }

    public Task<InventoryItem?> GetByProductIdAsync(
        string productId,
        CancellationToken cancellationToken = default)
    {
        CallCount++;
        return Task.FromResult(Find(productId));
    }

    public Task<InventoryItem?> GetForUpdateAsync(
        string productId,
        CancellationToken cancellationToken = default)
    {
        UpdateCallCount++;
        return Task.FromResult(Find(productId));
    }

    public Task<bool> TrySaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        SaveCallCount++;

        var saved = _saveResults.Count == 0 || _saveResults.Dequeue();
        if (!saved) _reservations.Clear();
        return Task.FromResult(saved);
    }

    public Task<InventoryReservation?> GetReservationForUpdateAsync(
        string reservationId,
        CancellationToken cancellationToken = default)
    {
        _reservations.TryGetValue(reservationId, out var reservation);
        return Task.FromResult(reservation);
    }

    public void AddReservation(InventoryReservation reservation)
    {
        _reservations[reservation.Id] = reservation;
    }

    private InventoryItem? Find(string productId)
    {
        return _inventoryItem?.ProductId == productId
            ? _inventoryItem
            : null;
    }
}
