using Payments.Domain.Transactions;

namespace Payments.Application.Features;

public sealed record PaymentResult(
    Guid TransactionId,
    string OrderId,
    decimal Amount,
    PaymentStatus Status,
    DateTimeOffset? ProcessedAt);
