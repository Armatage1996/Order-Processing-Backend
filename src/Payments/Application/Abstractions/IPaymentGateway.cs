namespace Payments.Application.Abstractions;

public interface IPaymentGateway
{
    Task<bool> ApproveAsync(string orderId, decimal amount, CancellationToken cancellationToken = default);
}
