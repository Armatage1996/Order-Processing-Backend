using Inventory.Domain.InventoryItems;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.Infrastructure.Persistence;

public static class InventoryDatabaseInitializer
{
    public static async Task InitializeAsync(
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        var keepAliveConnection = serviceProvider.GetRequiredService<SqliteConnection>();

        if (keepAliveConnection.State != System.Data.ConnectionState.Open)
        {
            await keepAliveConnection.OpenAsync(cancellationToken);
        }

        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();

        await dbContext.Database.EnsureCreatedAsync(cancellationToken);

        if (await dbContext.InventoryItems.AnyAsync(cancellationToken))
        {
            return;
        }

        dbContext.InventoryItems.AddRange(
            new InventoryItem("product-001", availableQuantity: 25),
            new InventoryItem("product-002", availableQuantity: 0),
            new InventoryItem("product-003", availableQuantity: 100));

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
