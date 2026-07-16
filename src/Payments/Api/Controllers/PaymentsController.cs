using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderProcessing.BuildingBlocks.Security;
using Payments.Api.Contracts;
using Payments.Application.Features;
using Payments.Application.Features.GetPayment;
using Payments.Application.Features.ProcessPayment;

namespace Payments.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.PaymentsProcess)]
[Route("api/payments")]
public sealed class PaymentsController : ControllerBase
{
    private readonly ProcessPaymentHandler _processPaymentHandler;
    private readonly GetPaymentHandler _getPaymentHandler;

    public PaymentsController(ProcessPaymentHandler processPaymentHandler, GetPaymentHandler getPaymentHandler)
    {
        _processPaymentHandler = processPaymentHandler;
        _getPaymentHandler = getPaymentHandler;
    }

    [HttpPost("process")]
    public async Task<ActionResult<PaymentResponse>> ProcessAsync(
        ProcessPaymentRequest request,
        CancellationToken cancellationToken)
    {
        if (request.TransactionId == Guid.Empty || request.Amount <= 0)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid payment",
                Detail = "A transaction ID and an amount greater than zero are required.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var result = await _processPaymentHandler.HandleAsync(
            new ProcessPaymentCommand(request.TransactionId, request.OrderId, request.Amount),
            cancellationToken);

        if (result is null)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Transaction already exists",
                Detail = "The transaction ID was already used for different payment details.",
                Status = StatusCodes.Status409Conflict
            });
        }

        return Ok(ToResponse(result));
    }

    [HttpGet("{transactionId:guid}")]
    public async Task<ActionResult<PaymentResponse>> GetAsync(
        Guid transactionId,
        CancellationToken cancellationToken)
    {
        var result = await _getPaymentHandler.HandleAsync(transactionId, cancellationToken);

        return result is null ? NotFound() : Ok(ToResponse(result));
    }

    private static PaymentResponse ToResponse(PaymentResult result)
    {
        return new PaymentResponse(
            result.TransactionId,
            result.OrderId,
            result.Amount,
            result.Status.ToString().ToLowerInvariant(),
            result.ProcessedAt);
    }
}
