using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Orders.Application.Abstractions;

namespace Orders.Api.ErrorHandling;

public sealed class OrdersExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problems;
    public OrdersExceptionHandler(IProblemDetailsService problems) => _problems = problems;

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var detail = exception switch
        {
            DownstreamServiceUnavailableException unavailable => $"{unavailable.ServiceName} is temporarily unavailable.",
            OrdersDatabaseUnavailableException => "The orders database is temporarily unavailable.",
            _ => null
        };

        if (detail is null) return false;

        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        context.Response.Headers.RetryAfter = "5";
        return await _problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Title = "Service unavailable",
                Detail = detail,
                Status = StatusCodes.Status503ServiceUnavailable
            }
        });
    }
}
