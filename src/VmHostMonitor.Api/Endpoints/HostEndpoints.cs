using VmHostMonitor.Core.Abstractions;

namespace VmHostMonitor.Api.Endpoints;

public static class HostEndpoints
{
    public static IEndpointRouteBuilder MapHostEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/host/metrics", async (IHostMetricsReader reader, CancellationToken ct) =>
                TypedResults.Ok(await reader.ReadAsync(ct)))
            .WithTags("Host");

        return app;
    }
}