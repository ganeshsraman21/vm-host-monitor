using VmHostMonitor.Core.Vms;

namespace VmHostMonitor.Core.Abstractions;

public interface IHypervisorClient
{
    Task<VmInfo> CreateVmAsync(string name, int cpuCores, int memoryMb, CancellationToken cancellationToken);
    Task<IReadOnlyList<VmInfo>> ListVmsAsync(CancellationToken cancellationToken);
    Task<VmInfo> GetVmAsync(Guid vmId, CancellationToken cancellationToken);
    Task<VmInfo> StartVmAsync(Guid vmId, CancellationToken cancellationToken);
    Task<VmInfo> StopVmAsync(Guid vmId, CancellationToken cancellationToken);
    Task<VmInfo> ForceStopVmAsync(Guid vmId, CancellationToken cancellationToken);
    Task<VmSnapshot> CreateSnapshotAsync(Guid vmId, string snapshotName, CancellationToken cancellationToken);
    Task DeleteVmAsync(Guid vmId, CancellationToken cancellationToken);
}