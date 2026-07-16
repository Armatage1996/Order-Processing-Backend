using Orders.Domain.Orders;

namespace Orders.UnitTests;

public sealed class OrderTests
{
    [Fact]
    public void NewOrder_CalculatesTotalAndStartsPending()
    {
        var order = new Order(
            Guid.NewGuid(),
            "customer-1",
            [new OrderItem("product-1", 2, 12.50m), new OrderItem("product-2", 1, 5m)],
            DateTimeOffset.UtcNow);

        Assert.Equal(30m, order.TotalAmount);
        Assert.Equal(OrderStatus.Pending, order.Status);
    }

    [Fact]
    public void ConfirmedOrder_CanShipButCannotCancel()
    {
        var order = CreateOrder();

        Assert.True(order.TryChangeStatus(OrderStatus.Confirmed, DateTimeOffset.UtcNow));
        Assert.False(order.TryChangeStatus(OrderStatus.Cancelled, DateTimeOffset.UtcNow));
        Assert.True(order.TryChangeStatus(OrderStatus.Shipped, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void NewOrder_RejectsDuplicateProducts()
    {
        var action = () => new Order(
            Guid.NewGuid(),
            "customer-1",
            [new OrderItem("product-1", 1, 10m), new OrderItem("product-1", 2, 10m)],
            DateTimeOffset.UtcNow);

        Assert.Throws<ArgumentException>(action);
    }

    private static Order CreateOrder()
    {
        return new Order(
            Guid.NewGuid(),
            "customer-1",
            [new OrderItem("product-1", 1, 10m)],
            DateTimeOffset.UtcNow);
    }
}
