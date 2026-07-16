namespace Payments.Application.Abstractions;

public sealed class PaymentsDatabaseUnavailableException : Exception
{
    public PaymentsDatabaseUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
