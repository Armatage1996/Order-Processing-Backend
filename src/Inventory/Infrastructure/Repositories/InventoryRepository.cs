using Inventory.Application.Abstractions.Persistence;
using Inventory.Domain.InventoryItems;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Repositories;

public sealed class InventoryRepository : IInventoryRepository
{
    private readonly InventoryDbContext _dbContext;
    private readonly InventoryDatabaseRetryPolicy _retryPolicy;

    public InventoryRepository(
        InventoryDbContext dbContext,
        InventoryDatabaseRetryPolicy retryPolicy)
    {
        _dbContext = dbContext;
        _retryPolicy = retryPolicy;
    }

    public Task<InventoryItem?> GetByProductIdAsync(
        string productId,
        CancellationToken cancellationToken = default)
    {
        return _retryPolicy.ExecuteAsync(
            token => _dbContext.InventoryItems
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    inventoryItem => inventoryItem.ProductId == productId,
                    token),
            cancellationToken);
    }

    public Task<InventoryItem?> GetForUpdateAsync(
        string productId,
        CancellationToken cancellationToken = default)
    {
        return _retryPolicy.ExecuteAsync(
            token => _dbContext.InventoryItems.SingleOrDefaultAsync(
                inventoryItem => inventoryItem.ProductId == productId,
                token),
            cancellationToken);
    }

    public async Task<bool> TrySaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _retryPolicy.ExecuteAsync(
                async token =>
                {
                    await _dbContext.SaveChangesAsync(token);
                    return true;
                },
                cancellationToken);

            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            // Someone else changed the stock first. The handler will reload it.
            _dbContext.ChangeTracker.Clear();
            return false;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is Microsoft.Data.Sqlite.SqliteException { SqliteErrorCode: 19 })
        {
            // The same reservation may have won the race in another request.
            _dbContext.ChangeTracker.Clear();
            return false;
        }
    }

    public Task<InventoryReservation?> GetReservationForUpdateAsync(
        string reservationId,
        CancellationToken cancellationToken = default)
    {
        return _retryPolicy.ExecuteAsync(
            token => _dbContext.InventoryReservations.SingleOrDefaultAsync(
                reservation => reservation.Id == reservationId,
                token),
            cancellationToken);
    }

    public void AddReservation(InventoryReservation reservation)
    {
        _dbContext.InventoryReservations.Add(reservation);
    }
}
