using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;

namespace OrderProcessing.BuildingBlocks.Observability;

public sealed class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-ID";

    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdMiddleware> _logger;

    public CorrelationIdMiddleware(
        RequestDelegate next,
        ILogger<CorrelationIdMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = GetCorrelationId(context.Request.Headers[HeaderName]);
        context.TraceIdentifier = correlationId;
        context.Response.Headers[HeaderName] = correlationId;

        using var loggingScope = _logger.BeginScope(
            "CorrelationId:{CorrelationId}",
            correlationId);

        var stopwatch = Stopwatch.StartNew();

        try
        {
            _logger.LogInformation(
                "Handling {HttpMethod} {RequestPath}",
                context.Request.Method,
                context.Request.Path);

            await _next(context);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Unhandled error while processing {HttpMethod} {RequestPath}",
                context.Request.Method,
                context.Request.Path);
            throw;
        }
        finally
        {
            stopwatch.Stop();
            _logger.LogInformation(
                "Completed {HttpMethod} {RequestPath} with {StatusCode} in {ElapsedMilliseconds} ms",
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                stopwatch.ElapsedMilliseconds);
        }
    }

    private static string GetCorrelationId(StringValues headerValues)
    {
        var suppliedCorrelationId = headerValues.FirstOrDefault();

        // Keep user supplied IDs safe for logs and response headers.
        if (IsValid(suppliedCorrelationId))
        {
            return suppliedCorrelationId!;
        }

        return Guid.NewGuid().ToString("N");
    }

    private static bool IsValid(string? correlationId)
    {
        return !string.IsNullOrWhiteSpace(correlationId)
            && correlationId.Length <= 128
            && correlationId.All(character =>
                char.IsLetterOrDigit(character)
                || character is '-' or '_' or '.');
    }
}
