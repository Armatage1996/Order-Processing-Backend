namespace Orders.Domain.Orders;

public sealed class Order
{
    private readonly List<OrderItem> _items = [];

    private Order()
    {
    }

    public Order(Guid id, string customerId, IEnumerable<OrderItem> items, DateTimeOffset createdAt)
    {
        if (id == Guid.Empty) throw new ArgumentException("An order ID is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(customerId)) throw new ArgumentException("A customer ID is required.", nameof(customerId));

        var orderItems = items.ToList();
        if (orderItems.Count == 0) throw new ArgumentException("An order needs at least one item.", nameof(items));
        if (orderItems.Select(item => item.ProductId).Distinct(StringComparer.Ordinal).Count() != orderItems.Count)
        {
            throw new ArgumentException("Each product may only appear once.", nameof(items));
        }

        Id = id;
        CustomerId = customerId.Trim();
        _items.AddRange(orderItems);
        TotalAmount = _items.Sum(item => item.Quantity * item.UnitPrice);
        Status = OrderStatus.Pending;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public string CustomerId { get; private set; } = string.Empty;
    public IReadOnlyCollection<OrderItem> Items => _items;
    public decimal TotalAmount { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public bool TryChangeStatus(OrderStatus status, DateTimeOffset changedAt)
    {
        var allowed = Status switch
        {
            OrderStatus.Pending => status is OrderStatus.Confirmed or OrderStatus.Cancelled,
            OrderStatus.Confirmed => status is OrderStatus.Shipped,
            _ => false
        };

        if (!allowed) return false;

        Status = status;
        UpdatedAt = changedAt;
        return true;
    }
}
