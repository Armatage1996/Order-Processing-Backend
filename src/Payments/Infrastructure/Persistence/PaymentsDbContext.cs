using Microsoft.EntityFrameworkCore;
using Payments.Domain.Transactions;

namespace Payments.Infrastructure.Persistence;

public sealed class PaymentsDbContext : DbContext
{
    public PaymentsDbContext(DbContextOptions<PaymentsDbContext> options) : base(options)
    {
    }

    public DbSet<PaymentTransaction> Transactions => Set<PaymentTransaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PaymentTransaction>(builder =>
        {
            builder.HasKey(transaction => transaction.TransactionId);
            builder.Property(transaction => transaction.OrderId).HasMaxLength(100);
            builder.Property(transaction => transaction.Amount).HasPrecision(18, 2);
            builder.Property(transaction => transaction.Status).HasConversion<string>();
        });
    }
}
