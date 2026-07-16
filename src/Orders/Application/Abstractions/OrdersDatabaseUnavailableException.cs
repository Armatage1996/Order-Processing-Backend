namespace Orders.Application.Abstractions;

public sealed class OrdersDatabaseUnavailableException : Exception
{
    public OrdersDatabaseUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
