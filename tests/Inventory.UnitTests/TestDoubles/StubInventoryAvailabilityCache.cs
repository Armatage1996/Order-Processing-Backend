using Inventory.Application.Abstractions.Caching;
using Inventory.Application.Features.CheckAvailability;

namespace Inventory.UnitTests.TestDoubles;

internal sealed class StubInventoryAvailabilityCache
    : IInventoryAvailabilityCache
{
    private InventoryAvailabilityResult? _availability;

    public StubInventoryAvailabilityCache(
        InventoryAvailabilityResult? availability = null)
    {
        _availability = availability;
    }

    public int RemoveCallCount { get; private set; }

    public Task<InventoryAvailabilityResult?> GetAsync(
        string productId,
        CancellationToken cancellationToken = default)
    {
        var result = _availability?.ProductId == productId
            ? _availability
            : null;

        return Task.FromResult(result);
    }

    public Task SetAsync(
        InventoryAvailabilityResult availability,
        CancellationToken cancellationToken = default)
    {
        _availability = availability;
        return Task.CompletedTask;
    }

    public Task RemoveAsync(
        string productId,
        CancellationToken cancellationToken = default)
    {
        RemoveCallCount++;

        if (_availability?.ProductId == productId)
        {
            _availability = null;
        }

        return Task.CompletedTask;
    }
}
