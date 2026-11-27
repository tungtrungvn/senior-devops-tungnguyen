using JtlDemo.Abstractions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace JtlDemo.Rest.Server;

public static class ApiEndpoints
{
    public static void MapApi(this IEndpointRouteBuilder endpoints,
        IEnumerable<IApiModule> modules, string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Missing connection string 'Wawi'.");
        }

        endpoints.MapGet("/healthz", () => Results.Ok(new { status = "ok" }));
        endpoints.MapGet("/api/_config", () => Results.Ok(new { configured = true }));

        foreach (var module in modules)
        {
            module.MapEndpoints(endpoints);
        }
    }
}
