using System.Net.Http.Headers;
using System.Net.Http.Json;
using OrderProcessing.BuildingBlocks.Security;
using Orders.Application.Abstractions;

namespace Orders.Infrastructure.Clients;

public sealed class PaymentServiceClient : IPaymentServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly IServiceTokenProvider _tokens;

    public PaymentServiceClient(HttpClient httpClient, IServiceTokenProvider tokens)
    {
        _httpClient = httpClient;
        _tokens = tokens;
    }

    public async Task<PaymentState> ProcessAsync(
        Guid transactionId,
        string orderId,
        decimal amount,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/payments/process");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _tokens.CreateToken("payments.process"));
        request.Content = JsonContent.Create(new { TransactionId = transactionId, OrderId = orderId, Amount = amount });

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if ((int)response.StatusCode >= 500) throw new DownstreamServiceUnavailableException("Payments");
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<PaymentState>(cancellationToken))!;
        }
        catch (HttpRequestException exception)
        {
            throw new DownstreamServiceUnavailableException("Payments", exception);
        }
    }
}
