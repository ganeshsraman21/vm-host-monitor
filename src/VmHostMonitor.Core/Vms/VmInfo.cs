namespace VmHostMonitor.Core.Vms;

public sealed record VmInfo(
    Guid Id,
    string Name,
    int CpuCores,
    int MemoryMb,
    VmState State,
    DateTimeOffset CreatedAt,
    IReadOnlyList<VmSnapshot> Snapshots);