namespace Orders.Application.Features.CreateOrder;

public sealed record CreateOrderItem(string ProductId, int Quantity, decimal UnitPrice);
public sealed record CreateOrderCommand(string CustomerId, IReadOnlyList<CreateOrderItem> Items);
public enum CreateOrderStatus { Confirmed, InsufficientInventory, PaymentFailed }
public sealed record CreateOrderResult(CreateOrderStatus Status, OrderResult Order);
