using Microsoft.AspNetCore.Http;
using OrderProcessing.BuildingBlocks.Observability;

namespace OrderProcessing.IntegrationTests;

public sealed class CorrelationIdDelegatingHandlerTests
{
    [Fact]
    public async Task SendAsync_AddsCurrentRequestCorrelationId()
    {
        const string correlationId = "order-flow-correlation-id";
        var context = new DefaultHttpContext { TraceIdentifier = correlationId };
        var captureHandler = new CaptureHandler();
        var handler = new CorrelationIdDelegatingHandler(
            new HttpContextAccessor { HttpContext = context })
        {
            InnerHandler = captureHandler
        };
        using var client = new HttpClient(handler);

        await client.GetAsync("http://inventory.test/api/inventory/product-1");

        Assert.Equal(
            correlationId,
            captureHandler.Request!.Headers
                .GetValues(CorrelationIdMiddleware.HeaderName)
                .Single());
    }

    private sealed class CaptureHandler : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        }
    }
}
