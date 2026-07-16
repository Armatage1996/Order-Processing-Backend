using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Inventory.Api.Contracts;
using Inventory.Api.Controllers;
using Inventory.Application.Abstractions.Persistence;
using Inventory.Domain.InventoryItems;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using OrderProcessing.BuildingBlocks.Observability;

namespace OrderProcessing.IntegrationTests;

public sealed class InventoryAvailabilityEndpointTests
    : IClassFixture<WebApplicationFactory<InventoryController>>
{
    private const string Issuer = "OrderProcessing";
    private const string Audience = "OrderProcessing.Api";
    private const string SigningKey =
        "development-only-order-processing-signing-key-2026";

    private readonly WebApplicationFactory<InventoryController> _factory;
    private readonly HttpClient _client;

    public InventoryAvailabilityEndpointTests(
        WebApplicationFactory<InventoryController> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateToken("inventory.read"));
    }

    [Fact]
    public async Task GetInventory_WhenProductExists_ReturnsInventoryItem()
    {
        var response = await _client.GetAsync("/api/inventory/product-001");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var inventory = await response.Content
            .ReadFromJsonAsync<InventoryAvailabilityResponse>();

        Assert.NotNull(inventory);
        Assert.Equal("product-001", inventory.ProductId);
        Assert.Equal(25, inventory.AvailableQuantity);
        Assert.Equal(0, inventory.ReservedQuantity);
    }

    [Fact]
    public async Task GetInventory_WhenProductDoesNotExist_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/api/inventory/missing-product");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetInventory_WhenProductIdIsWhitespace_ReturnsBadRequest()
    {
        var response = await _client.GetAsync("/api/inventory/%20");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetInventory_WithoutToken_ReturnsUnauthorized()
    {
        using var anonymousClient = _factory.CreateClient();

        var response = await anonymousClient.GetAsync(
            "/api/inventory/product-001");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.True(response.Headers.Contains(CorrelationIdMiddleware.HeaderName));
    }

    [Fact]
    public async Task GetInventory_WithoutInventoryScope_ReturnsForbidden()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateToken("orders.write"));

        var response = await client.GetAsync("/api/inventory/product-001");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetInventory_WithInvalidToken_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            "not-a-valid-jwt");

        var response = await client.GetAsync("/api/inventory/product-001");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ReserveAndRelease_WhenRequestsAreValid_UpdatesInventory()
    {
        using var client = CreateAuthenticatedClient("inventory.write");

        var initialResponse = await _client.GetAsync(
            "/api/inventory/product-003");
        Assert.Equal(HttpStatusCode.OK, initialResponse.StatusCode);

        var reserveResponse = await client.PostAsJsonAsync(
            "/api/inventory/product-003/reserve",
            new { ReservationId = "integration-reservation-flow", Quantity = 4 });

        Assert.Equal(HttpStatusCode.OK, reserveResponse.StatusCode);

        var reservedInventory = await reserveResponse.Content
            .ReadFromJsonAsync<InventoryAvailabilityResponse>();

        Assert.NotNull(reservedInventory);
        Assert.Equal(96, reservedInventory.AvailableQuantity);
        Assert.Equal(4, reservedInventory.ReservedQuantity);

        var repeatedReserveResponse = await client.PostAsJsonAsync(
            "/api/inventory/product-003/reserve",
            new { ReservationId = "integration-reservation-flow", Quantity = 4 });
        var repeatedReserveInventory = await repeatedReserveResponse.Content
            .ReadFromJsonAsync<InventoryAvailabilityResponse>();

        Assert.Equal(HttpStatusCode.OK, repeatedReserveResponse.StatusCode);
        Assert.NotNull(repeatedReserveInventory);
        Assert.Equal(96, repeatedReserveInventory.AvailableQuantity);
        Assert.Equal(4, repeatedReserveInventory.ReservedQuantity);

        var afterReserveResponse = await _client.GetAsync(
            "/api/inventory/product-003");
        var afterReserveInventory = await afterReserveResponse.Content
            .ReadFromJsonAsync<InventoryAvailabilityResponse>();

        Assert.NotNull(afterReserveInventory);
        Assert.Equal(96, afterReserveInventory.AvailableQuantity);
        Assert.Equal(4, afterReserveInventory.ReservedQuantity);

        var releaseResponse = await client.PostAsJsonAsync(
            "/api/inventory/product-003/release",
            new { ReservationId = "integration-reservation-flow", Quantity = 4 });

        Assert.Equal(HttpStatusCode.OK, releaseResponse.StatusCode);

        var releasedInventory = await releaseResponse.Content
            .ReadFromJsonAsync<InventoryAvailabilityResponse>();

        Assert.NotNull(releasedInventory);
        Assert.Equal(100, releasedInventory.AvailableQuantity);
        Assert.Equal(0, releasedInventory.ReservedQuantity);

        var repeatedReleaseResponse = await client.PostAsJsonAsync(
            "/api/inventory/product-003/release",
            new { ReservationId = "integration-reservation-flow", Quantity = 4 });
        var repeatedReleaseInventory = await repeatedReleaseResponse.Content
            .ReadFromJsonAsync<InventoryAvailabilityResponse>();

        Assert.Equal(HttpStatusCode.OK, repeatedReleaseResponse.StatusCode);
        Assert.NotNull(repeatedReleaseInventory);
        Assert.Equal(100, repeatedReleaseInventory.AvailableQuantity);
        Assert.Equal(0, repeatedReleaseInventory.ReservedQuantity);

        var afterReleaseResponse = await _client.GetAsync(
            "/api/inventory/product-003");
        var afterReleaseInventory = await afterReleaseResponse.Content
            .ReadFromJsonAsync<InventoryAvailabilityResponse>();

        Assert.NotNull(afterReleaseInventory);
        Assert.Equal(100, afterReleaseInventory.AvailableQuantity);
        Assert.Equal(0, afterReleaseInventory.ReservedQuantity);
    }

    [Fact]
    public async Task Reserve_WhenStockIsTooLow_ReturnsConflict()
    {
        using var client = CreateAuthenticatedClient("inventory.write");

        var response = await client.PostAsJsonAsync(
            "/api/inventory/product-002/reserve",
            new { ReservationId = "integration-reservation-low-stock", Quantity = 1 });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Reserve_WhenProductDoesNotExist_ReturnsNotFound()
    {
        using var client = CreateAuthenticatedClient("inventory.write");

        var response = await client.PostAsJsonAsync(
            "/api/inventory/missing-product/reserve",
            new { ReservationId = "integration-reservation-missing", Quantity = 1 });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Release_WhenReservedStockIsTooLow_ReturnsConflict()
    {
        using var client = CreateAuthenticatedClient("inventory.write");

        var response = await client.PostAsJsonAsync(
            "/api/inventory/product-001/release",
            new { ReservationId = "integration-reservation-release", Quantity = 1 });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Reserve_WithInvalidQuantity_ReturnsBadRequest()
    {
        using var client = CreateAuthenticatedClient("inventory.write");

        var response = await client.PostAsJsonAsync(
            "/api/inventory/product-001/reserve",
            new { ReservationId = "integration-reservation-invalid", Quantity = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Reserve_WithoutWriteScope_ReturnsForbidden()
    {
        using var client = CreateAuthenticatedClient("inventory.read");

        var response = await client.PostAsJsonAsync(
            "/api/inventory/product-001/reserve",
            new { ReservationId = "integration-reservation-forbidden", Quantity = 1 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetInventory_WithCorrelationId_EchoesCorrelationId()
    {
        const string correlationId = "integration-test-correlation-id";
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/inventory/product-001");
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, correlationId);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            correlationId,
            response.Headers.GetValues(CorrelationIdMiddleware.HeaderName).Single());
    }

    [Fact]
    public async Task GetInventory_WithUnsafeCorrelationId_ReplacesCorrelationId()
    {
        const string unsafeCorrelationId = "contains spaces";
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/inventory/product-001");
        request.Headers.Add(
            CorrelationIdMiddleware.HeaderName,
            unsafeCorrelationId);

        var response = await _client.SendAsync(request);
        var returnedCorrelationId = response.Headers
            .GetValues(CorrelationIdMiddleware.HeaderName)
            .Single();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEqual(unsafeCorrelationId, returnedCorrelationId);
        Assert.Equal(32, returnedCorrelationId.Length);
    }

    [Fact]
    public async Task GetSwagger_WithoutToken_ReturnsOk()
    {
        using var anonymousClient = _factory.CreateClient();

        var response = await anonymousClient.GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var swaggerDocument = await anonymousClient.GetFromJsonAsync<JsonElement>(
            "/swagger/v1/swagger.json");

        Assert.Equal(
            "bearer",
            swaggerDocument
                .GetProperty("components")
                .GetProperty("securitySchemes")
                .GetProperty("bearer")
                .GetProperty("scheme")
                .GetString());
        Assert.NotEmpty(
            swaggerDocument.GetProperty("security").EnumerateArray());
    }

    [Fact]
    public async Task GetHealthLive_WithoutToken_ReturnsHealthy()
    {
        using var anonymousClient = _factory.CreateClient();

        var response = await anonymousClient.GetAsync("/health/live");
        var health = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", health.GetProperty("status").GetString());
        Assert.Empty(health.GetProperty("checks").EnumerateArray());
    }

    [Fact]
    public async Task GetHealthReady_WhenDatabaseIsAvailable_ReturnsHealthy()
    {
        using var anonymousClient = _factory.CreateClient();

        var response = await anonymousClient.GetAsync("/health/ready");
        var health = await response.Content.ReadFromJsonAsync<JsonElement>();
        var checks = health.GetProperty("checks").EnumerateArray().ToArray();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", health.GetProperty("status").GetString());
        Assert.Contains(
            checks,
            check => check.GetProperty("name").GetString()
                == "inventory-database");
    }

    [Fact]
    public async Task GetInventory_WhenDatabaseIsUnavailable_ReturnsServiceUnavailable()
    {
        using var factory = _factory.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IInventoryRepository>();
                services.AddScoped<IInventoryRepository, UnavailableInventoryRepository>();
            }));
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateToken("inventory.read"));

        var response = await client.GetAsync(
            "/api/inventory/database-unavailable-product");
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(
            TimeSpan.FromSeconds(5),
            response.Headers.RetryAfter?.Delta);
        Assert.Equal(
            "Database unavailable",
            problem.GetProperty("title").GetString());
    }

    private static string CreateToken(string scope)
    {
        var now = DateTime.UtcNow;
        var signingCredentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims:
            [
                new Claim("sub", "integration-test-client"),
                new Claim("client_id", "integration-tests"),
                new Claim("scope", scope),
                new Claim("jti", Guid.NewGuid().ToString("N")),
                new Claim(
                    "iat",
                    new DateTimeOffset(now).ToUnixTimeSeconds().ToString(),
                    ClaimValueTypes.Integer64)
            ],
            notBefore: now,
            expires: now.AddMinutes(5),
            signingCredentials: signingCredentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private HttpClient CreateAuthenticatedClient(string scope)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateToken(scope));

        return client;
    }

    private sealed class UnavailableInventoryRepository : IInventoryRepository
    {
        public Task<InventoryItem?> GetByProductIdAsync(
            string productId,
            CancellationToken cancellationToken = default)
        {
            throw CreateException();
        }

        public Task<InventoryItem?> GetForUpdateAsync(
            string productId,
            CancellationToken cancellationToken = default)
        {
            throw CreateException();
        }

        public Task<bool> TrySaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            throw CreateException();
        }

        public Task<InventoryReservation?> GetReservationForUpdateAsync(
            string reservationId,
            CancellationToken cancellationToken = default)
        {
            throw CreateException();
        }

        public void AddReservation(InventoryReservation reservation)
        {
            throw CreateException();
        }

        private static DatabaseUnavailableException CreateException()
        {
            return new DatabaseUnavailableException(
                "The database is unavailable.",
                new InvalidOperationException("Test database failure."));
        }
    }
}
