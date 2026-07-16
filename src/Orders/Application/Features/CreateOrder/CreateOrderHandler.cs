using Orders.Application.Abstractions;
using Orders.Domain.Orders;

namespace Orders.Application.Features.CreateOrder;

public sealed class CreateOrderHandler
{
    private readonly IOrderRepository _orders;
    private readonly IInventoryServiceClient _inventory;
    private readonly IPaymentServiceClient _payments;

    public CreateOrderHandler(IOrderRepository orders, IInventoryServiceClient inventory, IPaymentServiceClient payments)
    {
        _orders = orders;
        _inventory = inventory;
        _payments = payments;
    }

    public async Task<CreateOrderResult> HandleAsync(CreateOrderCommand command, CancellationToken cancellationToken = default)
    {
        var order = new Order(
            Guid.NewGuid(),
            command.CustomerId,
            command.Items.Select(item => new OrderItem(item.ProductId, item.Quantity, item.UnitPrice)),
            DateTimeOffset.UtcNow);

        _orders.Add(order);
        await _orders.SaveChangesAsync(cancellationToken);

        foreach (var item in order.Items)
        {
            var inventory = await _inventory.GetAsync(item.ProductId, cancellationToken);
            if (inventory is null || inventory.AvailableQuantity < item.Quantity)
            {
                order.TryChangeStatus(OrderStatus.Cancelled, DateTimeOffset.UtcNow);
                await _orders.SaveChangesAsync(cancellationToken);
                return new CreateOrderResult(CreateOrderStatus.InsufficientInventory, OrderResult.From(order));
            }
        }

        var reservations = new List<(string ProductId, InventoryChangeRequest Request)>();

        try
        {
            var index = 0;
            foreach (var item in order.Items)
            {
                var request = new InventoryChangeRequest($"{order.Id:N}-{index++}", item.Quantity);
                if (!await _inventory.ReserveAsync(item.ProductId, request, cancellationToken))
                {
                    await ReleaseReservationsAsync(reservations, cancellationToken);
                    order.TryChangeStatus(OrderStatus.Cancelled, DateTimeOffset.UtcNow);
                    await _orders.SaveChangesAsync(cancellationToken);
                    return new CreateOrderResult(CreateOrderStatus.InsufficientInventory, OrderResult.From(order));
                }

                reservations.Add((item.ProductId, request));
            }

            var payment = await _payments.ProcessAsync(order.Id, order.Id.ToString(), order.TotalAmount, cancellationToken);
            if (!string.Equals(payment.Status, "completed", StringComparison.OrdinalIgnoreCase))
            {
                await ReleaseReservationsAsync(reservations, cancellationToken);
                order.TryChangeStatus(OrderStatus.Cancelled, DateTimeOffset.UtcNow);
                await _orders.SaveChangesAsync(cancellationToken);
                return new CreateOrderResult(CreateOrderStatus.PaymentFailed, OrderResult.From(order));
            }

            order.TryChangeStatus(OrderStatus.Confirmed, DateTimeOffset.UtcNow);
            await _orders.SaveChangesAsync(cancellationToken);
            return new CreateOrderResult(CreateOrderStatus.Confirmed, OrderResult.From(order));
        }
        catch
        {
            // Put back any stock we took before the service failed.
            await ReleaseReservationsAsync(reservations, CancellationToken.None);
            order.TryChangeStatus(OrderStatus.Cancelled, DateTimeOffset.UtcNow);
            await _orders.SaveChangesAsync(CancellationToken.None);
            throw;
        }
    }

    private async Task ReleaseReservationsAsync(
        IEnumerable<(string ProductId, InventoryChangeRequest Request)> reservations,
        CancellationToken cancellationToken)
    {
        foreach (var reservation in reservations.Reverse())
        {
            try
            {
                await _inventory.ReleaseAsync(reservation.ProductId, reservation.Request, cancellationToken);
            }
            catch (DownstreamServiceUnavailableException)
            {
                // One failed release should not stop the rest.
            }
        }
    }
}
