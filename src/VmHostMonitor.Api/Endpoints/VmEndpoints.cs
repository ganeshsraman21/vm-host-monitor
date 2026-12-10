using VmHostMonitor.Core.Abstractions;

namespace VmHostMonitor.Api.Endpoints;

public static class VmEndpoints
{
    public static IEndpointRouteBuilder MapVmEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/vms").WithTags("Virtual Machines");

        group.MapGet("/", async (IHypervisorClient hypervisor, CancellationToken ct) =>
            TypedResults.Ok(await hypervisor.ListVmsAsync(ct)));

        group.MapGet("/{id:guid}", async (Guid id, IHypervisorClient hypervisor, CancellationToken ct) =>
            TypedResults.Ok(await hypervisor.GetVmAsync(id, ct)));

        group.MapPost("/", async (CreateVmRequest request, IHypervisorClient hypervisor, CancellationToken ct) =>
        {
            var vm = await hypervisor.CreateVmAsync(request.Name, request.CpuCores, request.MemoryMb, ct);
            return TypedResults.Created($"/vms/{vm.Id}", vm);
        });

        group.MapPost("/{id:guid}/start", async (Guid id, IHypervisorClient hypervisor, CancellationToken ct) =>
            TypedResults.Ok(await hypervisor.StartVmAsync(id, ct)));

        group.MapPost("/{id:guid}/stop", async (Guid id, IHypervisorClient hypervisor, CancellationToken ct) =>
            TypedResults.Ok(await hypervisor.StopVmAsync(id, ct)));

        group.MapPost("/{id:guid}/force-stop", async (Guid id, IHypervisorClient hypervisor, CancellationToken ct) =>
            TypedResults.Ok(await hypervisor.ForceStopVmAsync(id, ct)));

        group.MapPost("/{id:guid}/snapshots", async (Guid id, CreateSnapshotRequest request, IHypervisorClient hypervisor, CancellationToken ct) =>
        {
            var snapshot = await hypervisor.CreateSnapshotAsync(id, request.Name, ct);
            return TypedResults.Created($"/vms/{id}/snapshots/{snapshot.Name}", snapshot);
        });

        group.MapDelete("/{id:guid}", async (Guid id, IHypervisorClient hypervisor, CancellationToken ct) =>
        {
            await hypervisor.DeleteVmAsync(id, ct);
            return TypedResults.NoContent();
        });

        return app;
    }
}

public sealed record CreateVmRequest(string Name, int CpuCores, int MemoryMb);

public sealed record CreateSnapshotRequest(string Name);