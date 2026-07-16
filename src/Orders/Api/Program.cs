using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.OpenApi;
using OrderProcessing.BuildingBlocks.Observability;
using OrderProcessing.BuildingBlocks.Security;
using Orders.Api.ErrorHandling;
using Orders.Application.Features.CreateOrder;
using Orders.Application.Features.GetOrders;
using Orders.Application.Features.UpdateOrderStatus;
using Orders.Infrastructure;
using Orders.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.AddServiceConsoleLogging(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<OrdersExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Enter a JWT access token."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("bearer", document)] = []
    });
});

builder.Services.AddScoped<CreateOrderHandler>();
builder.Services.AddScoped<GetOrderHandler>();
builder.Services.AddScoped<ListOrdersHandler>();
builder.Services.AddScoped<UpdateOrderStatusHandler>();
builder.Services.AddOrdersInfrastructure(builder.Configuration);

builder.Services.AddOrderProcessingSecurity(builder.Configuration);

var app = builder.Build();

app.UseCorrelationIds();
app.UseExceptionHandler();

if (builder.Configuration.GetValue<bool>("Features:SwaggerEnabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

await OrdersDatabaseInitializer.InitializeAsync(app.Services);

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

if (app.Environment.IsDevelopment())
{
    // Handy for Swagger while there is no local identity provider.
    app.MapGet("/dev/token", (IServiceTokenProvider tokens) => Results.Ok(new
    {
        AccessToken = tokens.CreateToken(
            AuthorizationPolicies.OrdersWrite,
            AuthorizationPolicies.InventoryRead,
            AuthorizationPolicies.InventoryWrite,
            AuthorizationPolicies.PaymentsProcess),
        ExpiresInSeconds = 300
    })).AllowAnonymous();
}

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
}).AllowAnonymous();

await app.RunAsync();
