using System.ComponentModel.DataAnnotations;

namespace Inventory.Api.Contracts;

public sealed record InventoryQuantityRequest(
    [Required, MaxLength(100)] string ReservationId,
    [Range(1, int.MaxValue)] int Quantity);
