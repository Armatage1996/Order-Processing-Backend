namespace Orders.Application.Abstractions;

public sealed record InventoryState(string ProductId, int AvailableQuantity, int ReservedQuantity);
public sealed record InventoryChangeRequest(string ReservationId, int Quantity);

public interface IInventoryServiceClient
{
    Task<InventoryState?> GetAsync(string productId, CancellationToken cancellationToken = default);
    Task<bool> ReserveAsync(string productId, InventoryChangeRequest request, CancellationToken cancellationToken = default);
    Task ReleaseAsync(string productId, InventoryChangeRequest request, CancellationToken cancellationToken = default);
}
