using Inventory.Domain.InventoryItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Persistence;

public sealed class InventoryItemConfiguration : IEntityTypeConfiguration<InventoryItem>
{
    public void Configure(EntityTypeBuilder<InventoryItem> builder)
    {
        builder.ToTable("InventoryItems");

        builder.HasKey(inventoryItem => inventoryItem.ProductId);

        builder.Property(inventoryItem => inventoryItem.ProductId)
            .HasMaxLength(100)
            .ValueGeneratedNever();

        builder.Property(inventoryItem => inventoryItem.AvailableQuantity)
            .IsRequired();

        builder.Property(inventoryItem => inventoryItem.ReservedQuantity)
            .IsRequired();

        builder.Property(inventoryItem => inventoryItem.Version)
            .IsConcurrencyToken()
            .IsRequired();
    }
}
