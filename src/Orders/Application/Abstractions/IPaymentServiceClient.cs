namespace Orders.Application.Abstractions;

public sealed record PaymentState(Guid TransactionId, string Status);

public interface IPaymentServiceClient
{
    Task<PaymentState> ProcessAsync(Guid transactionId, string orderId, decimal amount, CancellationToken cancellationToken = default);
}
