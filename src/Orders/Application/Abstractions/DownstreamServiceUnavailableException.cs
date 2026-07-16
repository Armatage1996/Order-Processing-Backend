namespace Orders.Application.Abstractions;

public sealed class DownstreamServiceUnavailableException : Exception
{
    public DownstreamServiceUnavailableException(string serviceName, Exception? innerException = null)
        : base($"{serviceName} is unavailable.", innerException)
    {
        ServiceName = serviceName;
    }

    public string ServiceName { get; }
}
