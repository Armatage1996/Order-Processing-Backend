using Payments.Application.Abstractions;
using Payments.Domain.Transactions;

namespace Payments.Application.Features.ProcessPayment;

public sealed class ProcessPaymentHandler
{
    private readonly IPaymentRepository _repository;
    private readonly IPaymentGateway _gateway;

    public ProcessPaymentHandler(IPaymentRepository repository, IPaymentGateway gateway)
    {
        _repository = repository;
        _gateway = gateway;
    }

    public async Task<PaymentResult?> HandleAsync(
        ProcessPaymentCommand command,
        CancellationToken cancellationToken = default)
    {
        var existing = await _repository.GetAsync(command.TransactionId, cancellationToken);

        if (existing is not null)
        {
            // A retry with the same ID must not charge the customer again.
            return existing.OrderId == command.OrderId && existing.Amount == command.Amount
                ? ToResult(existing)
                : null;
        }

        var transaction = new PaymentTransaction(command.TransactionId, command.OrderId, command.Amount);
        var approved = await _gateway.ApproveAsync(command.OrderId, command.Amount, cancellationToken);

        if (approved)
        {
            transaction.Complete(DateTimeOffset.UtcNow);
        }
        else
        {
            transaction.Fail(DateTimeOffset.UtcNow);
        }

        _repository.Add(transaction);
        await _repository.SaveChangesAsync(cancellationToken);

        return ToResult(transaction);
    }

    private static PaymentResult ToResult(PaymentTransaction transaction)
    {
        return new PaymentResult(
            transaction.TransactionId,
            transaction.OrderId,
            transaction.Amount,
            transaction.Status,
            transaction.ProcessedAt);
    }
}
