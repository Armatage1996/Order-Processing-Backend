using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Payments.Application.Abstractions;

namespace Payments.Api.ErrorHandling;

public sealed class PaymentsExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problems;

    public PaymentsExceptionHandler(IProblemDetailsService problems)
    {
        _problems = problems;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not PaymentsDatabaseUnavailableException) return false;

        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        context.Response.Headers.RetryAfter = "5";
        return await _problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Title = "Service unavailable",
                Detail = "The payments database is temporarily unavailable.",
                Status = StatusCodes.Status503ServiceUnavailable
            }
        });
    }
}
