using System.ComponentModel.DataAnnotations;

namespace Orders.Api.Contracts;

public sealed record CreateOrderItemRequest(
    [Required, MaxLength(100)] string ProductId,
    [Range(1, int.MaxValue)] int Quantity,
    decimal UnitPrice);

public sealed record CreateOrderRequest(
    [Required, MaxLength(100)] string CustomerId,
    [Required, MinLength(1)] IReadOnlyList<CreateOrderItemRequest> Items);

public sealed record UpdateOrderStatusRequest([Required] string Status);

public sealed record OrderItemResponse(string ProductId, int Quantity, decimal UnitPrice);
public sealed record OrderResponse(
    Guid Id,
    string CustomerId,
    IReadOnlyList<OrderItemResponse> Items,
    decimal TotalAmount,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
