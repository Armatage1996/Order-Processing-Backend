using Orders.Domain.Orders;

namespace Orders.Application.Abstractions;

public interface IOrderRepository
{
    Task<Order?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Order>> ListAsync(int page, int pageSize, CancellationToken cancellationToken = default);
    void Add(Order order);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
