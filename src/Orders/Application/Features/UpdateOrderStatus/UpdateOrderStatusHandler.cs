using Orders.Application.Abstractions;
using Orders.Domain.Orders;

namespace Orders.Application.Features.UpdateOrderStatus;

public enum UpdateOrderStatusResult { Updated, NotFound, InvalidChange }

public sealed class UpdateOrderStatusHandler
{
    private readonly IOrderRepository _orders;
    public UpdateOrderStatusHandler(IOrderRepository orders) => _orders = orders;

    public async Task<UpdateOrderStatusResult> HandleAsync(
        Guid id,
        OrderStatus status,
        CancellationToken cancellationToken = default)
    {
        var order = await _orders.GetAsync(id, cancellationToken);
        if (order is null) return UpdateOrderStatusResult.NotFound;
        if (!order.TryChangeStatus(status, DateTimeOffset.UtcNow)) return UpdateOrderStatusResult.InvalidChange;

        await _orders.SaveChangesAsync(cancellationToken);
        return UpdateOrderStatusResult.Updated;
    }
}
