using Microsoft.EntityFrameworkCore;
using Payments.Application.Abstractions;
using Payments.Domain.Transactions;

namespace Payments.Infrastructure.Persistence;

public sealed class PaymentRepository : IPaymentRepository
{
    private readonly PaymentsDbContext _dbContext;
    private readonly PaymentsDatabaseRetryPolicy _retryPolicy;

    public PaymentRepository(PaymentsDbContext dbContext, PaymentsDatabaseRetryPolicy retryPolicy)
    {
        _dbContext = dbContext;
        _retryPolicy = retryPolicy;
    }

    public Task<PaymentTransaction?> GetAsync(Guid transactionId, CancellationToken cancellationToken = default)
    {
        return _retryPolicy.ExecuteAsync(
            token => _dbContext.Transactions.SingleOrDefaultAsync(
                transaction => transaction.TransactionId == transactionId,
                token),
            cancellationToken);
    }

    public void Add(PaymentTransaction transaction)
    {
        _dbContext.Transactions.Add(transaction);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _retryPolicy.ExecuteAsync(
            token => _dbContext.SaveChangesAsync(token),
            cancellationToken);
    }
}
