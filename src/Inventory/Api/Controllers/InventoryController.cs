using Inventory.Api.Contracts;
using Inventory.Application.Features.CheckAvailability;
using Inventory.Application.Features.ReleaseInventory;
using Inventory.Application.Features.ReserveInventory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderProcessing.BuildingBlocks.Security;

namespace Inventory.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/inventory")]
public sealed class InventoryController : ControllerBase
{
    private readonly CheckInventoryAvailabilityHandler _checkAvailabilityHandler;
    private readonly ReserveInventoryHandler _reserveInventoryHandler;
    private readonly ReleaseInventoryHandler _releaseInventoryHandler;
    private readonly ILogger<InventoryController> _logger;

    public InventoryController(
        CheckInventoryAvailabilityHandler checkAvailabilityHandler,
        ReserveInventoryHandler reserveInventoryHandler,
        ReleaseInventoryHandler releaseInventoryHandler,
        ILogger<InventoryController> logger)
    {
        _checkAvailabilityHandler = checkAvailabilityHandler;
        _reserveInventoryHandler = reserveInventoryHandler;
        _releaseInventoryHandler = releaseInventoryHandler;
        _logger = logger;
    }

    [HttpGet("{productId}")]
    [Authorize(Policy = AuthorizationPolicies.InventoryRead)]
    [ProducesResponseType<InventoryAvailabilityResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<InventoryAvailabilityResponse>> GetByProductIdAsync(
        [FromRoute] string productId,
        CancellationToken cancellationToken)
    {
        if (!IsValidProductId(productId))
        {
            return InvalidProductId();
        }

        var result = await _checkAvailabilityHandler.HandleAsync(
            new CheckInventoryAvailabilityQuery(productId),
            cancellationToken);

        if (result is null)
        {
            return InventoryNotFound(productId);
        }

        return Ok(new InventoryAvailabilityResponse(
            result.ProductId,
            result.AvailableQuantity,
            result.ReservedQuantity));
    }

    [HttpPost("{productId}/reserve")]
    [Authorize(Policy = AuthorizationPolicies.InventoryWrite)]
    [ProducesResponseType<InventoryAvailabilityResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<InventoryAvailabilityResponse>> ReserveAsync(
        [FromRoute] string productId,
        [FromBody] InventoryQuantityRequest request,
        CancellationToken cancellationToken)
    {
        if (!IsValidProductId(productId))
        {
            return InvalidProductId();
        }

        var result = await _reserveInventoryHandler.HandleAsync(
            new ReserveInventoryCommand(productId, request.ReservationId, request.Quantity),
            cancellationToken);

        if (result.Status == ReserveInventoryStatus.NotFound)
        {
            return InventoryNotFound(productId);
        }

        if (result.Status == ReserveInventoryStatus.InsufficientInventory)
        {
            _logger.LogWarning(
                "Could not reserve {Quantity} units of {ProductId} because there is not enough stock.",
                request.Quantity,
                productId);

            return Conflict(new ProblemDetails
            {
                Title = "Insufficient inventory",
                Detail = $"There is not enough available inventory for product '{productId}'.",
                Status = StatusCodes.Status409Conflict
            });
        }

        if (result.Status == ReserveInventoryStatus.ConcurrencyConflict)
        {
            return InventoryChanged(productId);
        }

        if (result.Status == ReserveInventoryStatus.ReservationConflict)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Reservation ID conflict",
                Detail = "The reservation ID was already used for different details.",
                Status = StatusCodes.Status409Conflict
            });
        }

        _logger.LogInformation(
            "Reserved {Quantity} units of {ProductId}.",
            request.Quantity,
            productId);

        return Ok(ToResponse(result.Availability!));
    }

    [HttpPost("{productId}/release")]
    [Authorize(Policy = AuthorizationPolicies.InventoryWrite)]
    [ProducesResponseType<InventoryAvailabilityResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<InventoryAvailabilityResponse>> ReleaseAsync(
        [FromRoute] string productId,
        [FromBody] InventoryQuantityRequest request,
        CancellationToken cancellationToken)
    {
        if (!IsValidProductId(productId))
        {
            return InvalidProductId();
        }

        var result = await _releaseInventoryHandler.HandleAsync(
            new ReleaseInventoryCommand(productId, request.ReservationId, request.Quantity),
            cancellationToken);

        if (result.Status == ReleaseInventoryStatus.NotFound)
        {
            return InventoryNotFound(productId);
        }

        if (result.Status == ReleaseInventoryStatus.InsufficientReservedInventory)
        {
            _logger.LogWarning(
                "Could not release {Quantity} units of {ProductId} because there is not enough reserved stock.",
                request.Quantity,
                productId);

            return Conflict(new ProblemDetails
            {
                Title = "Insufficient reserved inventory",
                Detail = $"Product '{productId}' does not have enough reserved inventory to release.",
                Status = StatusCodes.Status409Conflict
            });
        }

        if (result.Status == ReleaseInventoryStatus.ConcurrencyConflict)
        {
            return InventoryChanged(productId);
        }

        if (result.Status == ReleaseInventoryStatus.ReservationConflict)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Reservation not found",
                Detail = "The reservation ID does not match this inventory change.",
                Status = StatusCodes.Status409Conflict
            });
        }

        _logger.LogInformation(
            "Released {Quantity} units of {ProductId}.",
            request.Quantity,
            productId);

        return Ok(ToResponse(result.Availability!));
    }

    private BadRequestObjectResult InvalidProductId()
    {
        return BadRequest(new ProblemDetails
        {
            Title = "Invalid product ID",
            Detail = "A product ID between 1 and 100 characters is required.",
            Status = StatusCodes.Status400BadRequest
        });
    }

    private NotFoundObjectResult InventoryNotFound(string productId)
    {
        _logger.LogInformation(
            "Inventory item not found for product {ProductId}.",
            productId);

        return NotFound(new ProblemDetails
        {
            Title = "Inventory item not found",
            Detail = $"No inventory item exists for product '{productId}'.",
            Status = StatusCodes.Status404NotFound
        });
    }

    private ConflictObjectResult InventoryChanged(string productId)
    {
        _logger.LogWarning(
            "Inventory kept changing for product {ProductId} while the request was running.",
            productId);

        return Conflict(new ProblemDetails
        {
            Title = "Inventory changed",
            Detail = "The inventory changed while this request was running. Try again.",
            Status = StatusCodes.Status409Conflict
        });
    }

    private static InventoryAvailabilityResponse ToResponse(
        InventoryAvailabilityResult availability)
    {
        return new InventoryAvailabilityResponse(
            availability.ProductId,
            availability.AvailableQuantity,
            availability.ReservedQuantity);
    }

    private static bool IsValidProductId(string productId)
    {
        return !string.IsNullOrWhiteSpace(productId)
            && productId.Length <= 100;
    }
}
