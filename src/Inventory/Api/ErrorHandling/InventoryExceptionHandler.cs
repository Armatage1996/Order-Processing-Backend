using Inventory.Application.Abstractions.Persistence;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.ErrorHandling;

public sealed class InventoryExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly ILogger<InventoryExceptionHandler> _logger;

    public InventoryExceptionHandler(
        IProblemDetailsService problemDetailsService,
        ILogger<InventoryExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not DatabaseUnavailableException)
        {
            return false;
        }

        _logger.LogError(
            exception,
            "The inventory database is unavailable.");

        httpContext.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        httpContext.Response.Headers.RetryAfter = "5";

        return await _problemDetailsService.TryWriteAsync(
            new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = new ProblemDetails
                {
                    Title = "Database unavailable",
                    Detail = "Inventory is temporarily unavailable. Try again shortly.",
                    Status = StatusCodes.Status503ServiceUnavailable
                }
            });
    }
}
