namespace Payments.Infrastructure.Processing;

public sealed class PaymentProcessingOptions
{
    public const string SectionName = "PaymentProcessing";
    public decimal FailureAmountThreshold { get; init; } = 10000m;
}
