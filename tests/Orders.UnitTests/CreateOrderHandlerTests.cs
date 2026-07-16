using Orders.Application.Abstractions;
using Orders.Application.Features.CreateOrder;
using Orders.Domain.Orders;

namespace Orders.UnitTests;

public sealed class CreateOrderHandlerTests
{
    [Fact]
    public async Task Handle_WhenStockAndPaymentSucceed_ConfirmsOrder()
    {
        var repository = new FakeOrderRepository();
        var inventory = new FakeInventoryClient();
        inventory.Stock["product-1"] = 10;
        var payments = new FakePaymentClient("completed");
        var handler = new CreateOrderHandler(repository, inventory, payments);

        var result = await handler.HandleAsync(CreateCommand());

        Assert.Equal(CreateOrderStatus.Confirmed, result.Status);
        Assert.Equal(OrderStatus.Confirmed, result.Order.Status);
        Assert.Single(inventory.Reserved);
        Assert.Empty(inventory.Released);
        Assert.Equal(20m, payments.LastAmount);
    }

    [Fact]
    public async Task Handle_WhenStockIsTooLow_CancelsWithoutCharging()
    {
        var repository = new FakeOrderRepository();
        var inventory = new FakeInventoryClient();
        inventory.Stock["product-1"] = 1;
        var payments = new FakePaymentClient("completed");
        var handler = new CreateOrderHandler(repository, inventory, payments);

        var result = await handler.HandleAsync(CreateCommand());

        Assert.Equal(CreateOrderStatus.InsufficientInventory, result.Status);
        Assert.Equal(OrderStatus.Cancelled, result.Order.Status);
        Assert.Empty(inventory.Reserved);
        Assert.Equal(0, payments.CallCount);
    }

    [Fact]
    public async Task Handle_WhenPaymentFails_ReleasesStockAndCancelsOrder()
    {
        var repository = new FakeOrderRepository();
        var inventory = new FakeInventoryClient();
        inventory.Stock["product-1"] = 10;
        var payments = new FakePaymentClient("failed");
        var handler = new CreateOrderHandler(repository, inventory, payments);

        var result = await handler.HandleAsync(CreateCommand());

        Assert.Equal(CreateOrderStatus.PaymentFailed, result.Status);
        Assert.Equal(OrderStatus.Cancelled, result.Order.Status);
        Assert.Single(inventory.Reserved);
        Assert.Single(inventory.Released);
        Assert.Equal(inventory.Reserved[0].Request, inventory.Released[0].Request);
    }

    private static CreateOrderCommand CreateCommand()
    {
        return new CreateOrderCommand(
            "customer-1",
            [new CreateOrderItem("product-1", 2, 10m)]);
    }

    private sealed class FakeOrderRepository : IOrderRepository
    {
        private readonly List<Order> _orders = [];

        public Task<Order?> GetAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_orders.SingleOrDefault(order => order.Id == id));
        }

        public Task<IReadOnlyList<Order>> ListAsync(int page, int pageSize, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Order>>(_orders.Skip((page - 1) * pageSize).Take(pageSize).ToList());
        }

        public void Add(Order order) => _orders.Add(order);

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeInventoryClient : IInventoryServiceClient
    {
        public Dictionary<string, int> Stock { get; } = [];
        public List<(string ProductId, InventoryChangeRequest Request)> Reserved { get; } = [];
        public List<(string ProductId, InventoryChangeRequest Request)> Released { get; } = [];

        public Task<InventoryState?> GetAsync(string productId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                Stock.TryGetValue(productId, out var quantity)
                    ? new InventoryState(productId, quantity, 0)
                    : null);
        }

        public Task<bool> ReserveAsync(
            string productId,
            InventoryChangeRequest request,
            CancellationToken cancellationToken = default)
        {
            Reserved.Add((productId, request));
            return Task.FromResult(true);
        }

        public Task ReleaseAsync(
            string productId,
            InventoryChangeRequest request,
            CancellationToken cancellationToken = default)
        {
            Released.Add((productId, request));
            return Task.CompletedTask;
        }
    }

    private sealed class FakePaymentClient : IPaymentServiceClient
    {
        private readonly string _status;

        public FakePaymentClient(string status) => _status = status;

        public int CallCount { get; private set; }
        public decimal LastAmount { get; private set; }

        public Task<PaymentState> ProcessAsync(
            Guid transactionId,
            string orderId,
            decimal amount,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            LastAmount = amount;
            return Task.FromResult(new PaymentState(transactionId, _status));
        }
    }
}
