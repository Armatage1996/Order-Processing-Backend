using Microsoft.EntityFrameworkCore;
using Orders.Application.Abstractions;
using Orders.Domain.Orders;

namespace Orders.Infrastructure.Persistence;

public sealed class OrderRepository : IOrderRepository
{
    private readonly OrdersDbContext _dbContext;
    private readonly OrdersDatabaseRetryPolicy _retryPolicy;

    public OrderRepository(OrdersDbContext dbContext, OrdersDatabaseRetryPolicy retryPolicy)
    {
        _dbContext = dbContext;
        _retryPolicy = retryPolicy;
    }

    public Task<Order?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _retryPolicy.ExecuteAsync(
            token => _dbContext.Orders.Include(order => order.Items)
                .SingleOrDefaultAsync(order => order.Id == id, token),
            cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> ListAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        return await _retryPolicy.ExecuteAsync(
            token => _dbContext.Orders.AsNoTracking()
                .Include(order => order.Items)
                .OrderByDescending(order => order.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(token),
            cancellationToken);
    }

    public void Add(Order order) => _dbContext.Orders.Add(order);
    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _retryPolicy.ExecuteAsync(
            token => _dbContext.SaveChangesAsync(token),
            cancellationToken);
    }
}
