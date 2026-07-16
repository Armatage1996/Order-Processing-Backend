using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using OrderProcessing.BuildingBlocks.Security;
using Orders.Application.Abstractions;

namespace Orders.Infrastructure.Clients;

public sealed class InventoryServiceClient : IInventoryServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly IServiceTokenProvider _tokens;

    public InventoryServiceClient(HttpClient httpClient, IServiceTokenProvider tokens)
    {
        _httpClient = httpClient;
        _tokens = tokens;
    }

    public async Task<InventoryState?> GetAsync(string productId, CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(HttpMethod.Get, $"api/inventory/{Uri.EscapeDataString(productId)}", "inventory.read");
        using var response = await SendAsync(request, "Inventory", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<InventoryState>(cancellationToken);
    }

    public async Task<bool> ReserveAsync(
        string productId,
        InventoryChangeRequest change,
        CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(HttpMethod.Post, $"api/inventory/{Uri.EscapeDataString(productId)}/reserve", "inventory.write");
        request.Content = JsonContent.Create(change);
        using var response = await SendAsync(request, "Inventory", cancellationToken);
        if (response.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.NotFound) return false;
        response.EnsureSuccessStatusCode();
        return true;
    }

    public async Task ReleaseAsync(
        string productId,
        InventoryChangeRequest change,
        CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(HttpMethod.Post, $"api/inventory/{Uri.EscapeDataString(productId)}/release", "inventory.write");
        request.Content = JsonContent.Create(change);
        using var response = await SendAsync(request, "Inventory", cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string uri, string scope)
    {
        var request = new HttpRequestMessage(method, uri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _tokens.CreateToken(scope));
        return request;
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, string serviceName, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _httpClient.SendAsync(request, cancellationToken);
            if ((int)response.StatusCode >= 500)
            {
                response.Dispose();
                throw new DownstreamServiceUnavailableException(serviceName);
            }
            return response;
        }
        catch (HttpRequestException exception)
        {
            throw new DownstreamServiceUnavailableException(serviceName, exception);
        }
    }
}
