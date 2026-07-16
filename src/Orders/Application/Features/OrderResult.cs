using Orders.Domain.Orders;

namespace Orders.Application.Features;

public sealed record OrderItemResult(string ProductId, int Quantity, decimal UnitPrice);
public sealed record OrderResult(
    Guid Id,
    string CustomerId,
    IReadOnlyList<OrderItemResult> Items,
    decimal TotalAmount,
    OrderStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static OrderResult From(Order order) => new(
        order.Id,
        order.CustomerId,
        order.Items.Select(item => new OrderItemResult(item.ProductId, item.Quantity, item.UnitPrice)).ToList(),
        order.TotalAmount,
        order.Status,
        order.CreatedAt,
        order.UpdatedAt);
}
