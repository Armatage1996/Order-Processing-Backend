namespace Inventory.Infrastructure.Configuration;

public sealed class InventoryCacheOptions
{
    public const string SectionName = "Caching";

    public string Provider { get; init; } = "Memory";

    public int AvailabilityTtlSeconds { get; init; } = 60;
}
