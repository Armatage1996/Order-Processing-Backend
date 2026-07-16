using Orders.Application.Abstractions;

namespace Orders.Application.Features.GetOrders;

public sealed class GetOrderHandler
{
    private readonly IOrderRepository _orders;
    public GetOrderHandler(IOrderRepository orders) => _orders = orders;

    public async Task<OrderResult?> HandleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var order = await _orders.GetAsync(id, cancellationToken);
        return order is null ? null : OrderResult.From(order);
    }
}

public sealed class ListOrdersHandler
{
    private readonly IOrderRepository _orders;
    public ListOrdersHandler(IOrderRepository orders) => _orders = orders;

    public async Task<IReadOnlyList<OrderResult>> HandleAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var orders = await _orders.ListAsync(page, pageSize, cancellationToken);
        return orders.Select(OrderResult.From).ToList();
    }
}
