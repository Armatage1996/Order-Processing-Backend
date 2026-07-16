using Inventory.Application.Features.CheckAvailability;
using Inventory.Application.Features.ReleaseInventory;
using Inventory.Application.Features.ReserveInventory;
using Inventory.Api.ErrorHandling;
using Inventory.Api.Health;
using Inventory.Infrastructure;
using Inventory.Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.OpenApi;
using OrderProcessing.BuildingBlocks.Observability;
using OrderProcessing.BuildingBlocks.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.AddServiceConsoleLogging(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<InventoryExceptionHandler>();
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

builder.Services.AddScoped<CheckInventoryAvailabilityHandler>();
builder.Services.AddScoped<ReserveInventoryHandler>();
builder.Services.AddScoped<ReleaseInventoryHandler>();
builder.Services.AddInventoryInfrastructure(builder.Configuration);
builder.Services.AddOrderProcessingSecurity(builder.Configuration);

var app = builder.Build();

app.UseCorrelationIds();
app.UseExceptionHandler();

if (builder.Configuration.GetValue<bool>("Features:SwaggerEnabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

await InventoryDatabaseInitializer.InitializeAsync(app.Services);

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
    ResponseWriter = HealthCheckResponseWriter.WriteAsync
}).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = healthCheck => healthCheck.Tags.Contains("ready"),
    ResponseWriter = HealthCheckResponseWriter.WriteAsync
}).AllowAnonymous();

await app.RunAsync();
