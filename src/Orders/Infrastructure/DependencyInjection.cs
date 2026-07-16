using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using OrderProcessing.BuildingBlocks.Observability;
using Orders.Application.Abstractions;
using Orders.Infrastructure.Clients;
using Orders.Infrastructure.Persistence;

namespace Orders.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddOrdersInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("OrdersDatabase");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("ConnectionStrings:OrdersDatabase is required.");
        }

        var inventoryUrl = configuration["Services:Inventory:BaseUrl"];
        var paymentsUrl = configuration["Services:Payments:BaseUrl"];
        if (!Uri.TryCreate(inventoryUrl, UriKind.Absolute, out var inventoryBaseUri)
            || !Uri.TryCreate(paymentsUrl, UriKind.Absolute, out var paymentsBaseUri))
        {
            throw new InvalidOperationException("Inventory and Payments service URLs are required.");
        }

        services.AddSingleton(new SqliteConnection(connectionString));
        services.AddDbContext<OrdersDbContext>(options => options.UseSqlite(connectionString));
        services.AddHealthChecks().AddDbContextCheck<OrdersDbContext>(
            "orders-database",
            failureStatus: HealthStatus.Unhealthy,
            tags: ["ready"]);
        services.AddScoped<OrdersDatabaseRetryPolicy>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddHttpContextAccessor();
        services.AddTransient<CorrelationIdDelegatingHandler>();
        services.AddHttpClient<IInventoryServiceClient, InventoryServiceClient>(client =>
        {
            client.BaseAddress = inventoryBaseUri;
            client.Timeout = TimeSpan.FromSeconds(5);
        }).AddHttpMessageHandler<CorrelationIdDelegatingHandler>();
        services.AddHttpClient<IPaymentServiceClient, PaymentServiceClient>(client =>
        {
            client.BaseAddress = paymentsBaseUri;
            client.Timeout = TimeSpan.FromSeconds(5);
        }).AddHttpMessageHandler<CorrelationIdDelegatingHandler>();

        return services;
    }
}
