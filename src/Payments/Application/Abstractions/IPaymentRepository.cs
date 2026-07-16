using Payments.Domain.Transactions;

namespace Payments.Application.Abstractions;

public interface IPaymentRepository
{
    Task<PaymentTransaction?> GetAsync(Guid transactionId, CancellationToken cancellationToken = default);
    void Add(PaymentTransaction transaction);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
