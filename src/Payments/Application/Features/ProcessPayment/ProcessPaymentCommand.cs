namespace Payments.Application.Features.ProcessPayment;

public sealed record ProcessPaymentCommand(Guid TransactionId, string OrderId, decimal Amount);
