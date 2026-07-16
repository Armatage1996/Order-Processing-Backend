using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Orders.Infrastructure.Persistence;

public static class OrdersDatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var connection = services.GetRequiredService<SqliteConnection>();
        await connection.OpenAsync();
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        await context.Database.EnsureCreatedAsync();
    }
}
