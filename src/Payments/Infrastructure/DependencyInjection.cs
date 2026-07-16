using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Payments.Application.Abstractions;
using Payments.Infrastructure.Persistence;
using Payments.Infrastructure.Processing;

namespace Payments.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPaymentsInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("PaymentsDatabase");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("ConnectionStrings:PaymentsDatabase is required.");
        }

        services.Configure<PaymentProcessingOptions>(
            configuration.GetRequiredSection(PaymentProcessingOptions.SectionName));
        services.AddSingleton(new SqliteConnection(connectionString));
        services.AddDbContext<PaymentsDbContext>(options => options.UseSqlite(connectionString));
        services.AddHealthChecks().AddDbContextCheck<PaymentsDbContext>(
            "payments-database",
            failureStatus: HealthStatus.Unhealthy,
            tags: ["ready"]);
        services.AddScoped<PaymentsDatabaseRetryPolicy>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IPaymentGateway, ConfiguredPaymentGateway>();

        return services;
    }
}
