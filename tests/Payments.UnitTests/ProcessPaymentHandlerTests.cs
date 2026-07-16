using Payments.Application.Abstractions;
using Payments.Application.Features.ProcessPayment;
using Payments.Domain.Transactions;

namespace Payments.UnitTests;

public sealed class ProcessPaymentHandlerTests
{
    [Fact]
    public async Task Handle_WhenGatewayApproves_CompletesPayment()
    {
        var repository = new FakePaymentRepository();
        var gateway = new FakePaymentGateway(true);
        var handler = new ProcessPaymentHandler(repository, gateway);
        var command = new ProcessPaymentCommand(Guid.NewGuid(), "order-1", 25m);

        var result = await handler.HandleAsync(command);

        Assert.NotNull(result);
        Assert.Equal(PaymentStatus.Completed, result.Status);
        Assert.NotNull(result.ProcessedAt);
        Assert.Equal(1, repository.SaveCount);
    }

    [Fact]
    public async Task Handle_WhenGatewayDeclines_FailsPayment()
    {
        var handler = new ProcessPaymentHandler(
            new FakePaymentRepository(),
            new FakePaymentGateway(false));

        var result = await handler.HandleAsync(
            new ProcessPaymentCommand(Guid.NewGuid(), "order-1", 25m));

        Assert.NotNull(result);
        Assert.Equal(PaymentStatus.Failed, result.Status);
    }

    [Fact]
    public async Task Handle_WhenSameRequestIsRetried_ReturnsSavedResultWithoutChargingAgain()
    {
        var repository = new FakePaymentRepository();
        var gateway = new FakePaymentGateway(true);
        var handler = new ProcessPaymentHandler(repository, gateway);
        var command = new ProcessPaymentCommand(Guid.NewGuid(), "order-1", 25m);

        var first = await handler.HandleAsync(command);
        var second = await handler.HandleAsync(command);

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.Equal(first, second);
        Assert.Equal(1, gateway.CallCount);
        Assert.Equal(1, repository.SaveCount);
    }

    [Fact]
    public async Task Handle_WhenTransactionIdHasDifferentDetails_ReturnsConflictResult()
    {
        var repository = new FakePaymentRepository();
        var gateway = new FakePaymentGateway(true);
        var handler = new ProcessPaymentHandler(repository, gateway);
        var transactionId = Guid.NewGuid();

        await handler.HandleAsync(new ProcessPaymentCommand(transactionId, "order-1", 25m));
        var result = await handler.HandleAsync(
            new ProcessPaymentCommand(transactionId, "order-2", 30m));

        Assert.Null(result);
        Assert.Equal(1, gateway.CallCount);
    }

    private sealed class FakePaymentRepository : IPaymentRepository
    {
        private readonly Dictionary<Guid, PaymentTransaction> _transactions = [];

        public int SaveCount { get; private set; }

        public Task<PaymentTransaction?> GetAsync(
            Guid transactionId,
            CancellationToken cancellationToken = default)
        {
            _transactions.TryGetValue(transactionId, out var transaction);
            return Task.FromResult(transaction);
        }

        public void Add(PaymentTransaction transaction)
        {
            _transactions.Add(transaction.TransactionId, transaction);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class FakePaymentGateway : IPaymentGateway
    {
        private readonly bool _approved;

        public FakePaymentGateway(bool approved) => _approved = approved;

        public int CallCount { get; private set; }

        public Task<bool> ApproveAsync(
            string orderId,
            decimal amount,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            return Task.FromResult(_approved);
        }
    }
}
