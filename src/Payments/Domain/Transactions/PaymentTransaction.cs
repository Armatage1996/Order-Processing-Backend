namespace Payments.Domain.Transactions;

public sealed class PaymentTransaction
{
    private PaymentTransaction()
    {
    }

    public PaymentTransaction(Guid transactionId, string orderId, decimal amount)
    {
        if (transactionId == Guid.Empty)
        {
            throw new ArgumentException("A transaction ID is required.", nameof(transactionId));
        }

        if (string.IsNullOrWhiteSpace(orderId))
        {
            throw new ArgumentException("An order ID is required.", nameof(orderId));
        }

        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "The amount must be greater than zero.");
        }

        TransactionId = transactionId;
        OrderId = orderId.Trim();
        Amount = amount;
        Status = PaymentStatus.Pending;
    }

    public Guid TransactionId { get; private set; }
    public string OrderId { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public PaymentStatus Status { get; private set; }
    public DateTimeOffset? ProcessedAt { get; private set; }

    public void Complete(DateTimeOffset processedAt)
    {
        Status = PaymentStatus.Completed;
        ProcessedAt = processedAt;
    }

    public void Fail(DateTimeOffset processedAt)
    {
        Status = PaymentStatus.Failed;
        ProcessedAt = processedAt;
    }
}
