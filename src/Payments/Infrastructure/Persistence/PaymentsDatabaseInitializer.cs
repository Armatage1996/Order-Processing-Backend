using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Payments.Infrastructure.Persistence;

public static class PaymentsDatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var connection = services.GetRequiredService<SqliteConnection>();
        await connection.OpenAsync();
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        await context.Database.EnsureCreatedAsync();
    }
}
