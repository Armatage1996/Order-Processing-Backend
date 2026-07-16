using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.OpenApi;
using OrderProcessing.BuildingBlocks.Observability;
using OrderProcessing.BuildingBlocks.Security;
using Payments.Api.ErrorHandling;
using Payments.Application.Features.GetPayment;
using Payments.Application.Features.ProcessPayment;
using Payments.Infrastructure;
using Payments.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.AddServiceConsoleLogging(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<PaymentsExceptionHandler>();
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

builder.Services.AddScoped<ProcessPaymentHandler>();
builder.Services.AddScoped<GetPaymentHandler>();
builder.Services.AddPaymentsInfrastructure(builder.Configuration);

builder.Services.AddOrderProcessingSecurity(builder.Configuration);

var app = builder.Build();

app.UseCorrelationIds();
app.UseExceptionHandler();

if (builder.Configuration.GetValue<bool>("Features:SwaggerEnabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

await PaymentsDatabaseInitializer.InitializeAsync(app.Services);

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
}).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
}).AllowAnonymous();

await app.RunAsync();
