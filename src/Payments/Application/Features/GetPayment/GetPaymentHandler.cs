using Payments.Application.Abstractions;

namespace Payments.Application.Features.GetPayment;

public sealed class GetPaymentHandler
{
    private readonly IPaymentRepository _repository;

    public GetPaymentHandler(IPaymentRepository repository)
    {
        _repository = repository;
    }

    public async Task<PaymentResult?> HandleAsync(Guid transactionId, CancellationToken cancellationToken = default)
    {
        var transaction = await _repository.GetAsync(transactionId, cancellationToken);

        return transaction is null
            ? null
            : new PaymentResult(
                transaction.TransactionId,
                transaction.OrderId,
                transaction.Amount,
                transaction.Status,
                transaction.ProcessedAt);
    }
}
