using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderProcessing.BuildingBlocks.Security;
using Orders.Api.Contracts;
using Orders.Application.Features;
using Orders.Application.Features.CreateOrder;
using Orders.Application.Features.GetOrders;
using Orders.Application.Features.UpdateOrderStatus;
using Orders.Domain.Orders;

namespace Orders.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.OrdersWrite)]
[Route("api/orders")]
public sealed class OrdersController : ControllerBase
{
    private readonly CreateOrderHandler _create;
    private readonly GetOrderHandler _get;
    private readonly ListOrdersHandler _list;
    private readonly UpdateOrderStatusHandler _update;

    public OrdersController(CreateOrderHandler create, GetOrderHandler get, ListOrdersHandler list, UpdateOrderStatusHandler update)
    {
        _create = create;
        _get = get;
        _list = list;
        _update = update;
    }

    [HttpPost]
    public async Task<ActionResult<OrderResponse>> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        if (request.Items.Any(item => item.UnitPrice <= 0))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid unit price",
                Detail = "Every unit price must be greater than zero.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var result = await _create.HandleAsync(
            new CreateOrderCommand(
                request.CustomerId,
                request.Items.Select(item => new CreateOrderItem(item.ProductId, item.Quantity, item.UnitPrice)).ToList()),
            cancellationToken);

        var response = ToResponse(result.Order);
        return result.Status switch
        {
            CreateOrderStatus.Confirmed => Created($"/api/orders/{response.Id}", response),
            CreateOrderStatus.InsufficientInventory => Conflict(new ProblemDetails
            {
                Title = "Insufficient inventory",
                Detail = "One or more order items are unavailable.",
                Status = StatusCodes.Status409Conflict
            }),
            _ => Conflict(new ProblemDetails
            {
                Title = "Payment failed",
                Detail = "The payment failed and reserved inventory was released.",
                Status = StatusCodes.Status409Conflict
            })
        };
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderResponse>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await _get.HandleAsync(id, cancellationToken);
        return result is null ? NotFound() : Ok(ToResponse(result));
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> ListAsync(
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var results = await _list.HandleAsync(page, pageSize, cancellationToken);
        return Ok(results.Select(ToResponse).ToList());
    }

    [HttpPut("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatusAsync(Guid id, UpdateOrderStatusRequest request, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<OrderStatus>(request.Status, true, out var status))
        {
            return BadRequest(new ProblemDetails { Title = "Invalid order status", Status = 400 });
        }

        var result = await _update.HandleAsync(id, status, cancellationToken);
        return result switch
        {
            UpdateOrderStatusResult.Updated => NoContent(),
            UpdateOrderStatusResult.NotFound => NotFound(),
            _ => Conflict(new ProblemDetails { Title = "Invalid status change", Status = 409 })
        };
    }

    private static OrderResponse ToResponse(OrderResult order)
    {
        return new OrderResponse(
            order.Id,
            order.CustomerId,
            order.Items.Select(item => new OrderItemResponse(item.ProductId, item.Quantity, item.UnitPrice)).ToList(),
            order.TotalAmount,
            order.Status.ToString().ToLowerInvariant(),
            order.CreatedAt,
            order.UpdatedAt);
    }
}
