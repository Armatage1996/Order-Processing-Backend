using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Inventory.Api.Health;

public static class HealthCheckResponseWriter
{
    public static Task WriteAsync(
        HttpContext context,
        HealthReport report)
    {
        context.Response.ContentType = "application/json";

        var response = new
        {
            Status = report.Status.ToString(),
            Checks = report.Entries.Select(entry => new
            {
                Name = entry.Key,
                Status = entry.Value.Status.ToString(),
                entry.Value.Description
            })
        };

        return context.Response.WriteAsJsonAsync(
            response,
            context.RequestAborted);
    }
}
