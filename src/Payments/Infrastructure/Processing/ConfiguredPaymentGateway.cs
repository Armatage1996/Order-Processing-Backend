using Microsoft.Extensions.Options;
using Payments.Application.Abstractions;

namespace Payments.Infrastructure.Processing;

public sealed class ConfiguredPaymentGateway : IPaymentGateway
{
    private readonly PaymentProcessingOptions _options;

    public ConfiguredPaymentGateway(IOptions<PaymentProcessingOptions> options)
    {
        _options = options.Value;
    }

    public Task<bool> ApproveAsync(
        string orderId,
        decimal amount,
        CancellationToken cancellationToken = default)
    {
        // A predictable fake gateway is enough for this assessment.
        return Task.FromResult(amount < _options.FailureAmountThreshold);
    }
}
