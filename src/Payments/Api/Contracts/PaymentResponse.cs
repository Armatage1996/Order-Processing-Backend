namespace Payments.Api.Contracts;

public sealed record PaymentResponse(
    Guid TransactionId,
    string OrderId,
    decimal Amount,
    string Status,
    DateTimeOffset? ProcessedAt);
