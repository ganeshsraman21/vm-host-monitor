namespace VmHostMonitor.Core.Vms;

public sealed class VirtualMachine
{
    private readonly List<VmSnapshot> _snapshots = [];

    public VirtualMachine(string name, int cpuCores, int memoryMb, DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfLessThan(cpuCores, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(memoryMb, 256);

        Id = Guid.NewGuid();
        Name = name;
        CpuCores = cpuCores;
        MemoryMb = memoryMb;
        CreatedAt = createdAt;
        State = VmState.Stopped;
    }

    public Guid Id { get; }
    public string Name { get; }
    public int CpuCores { get; }
    public int MemoryMb { get; }
    public DateTimeOffset CreatedAt { get; }
    public VmState State { get; private set; }

    public void BeginStart() => Transition(VmState.Stopped, VmState.Starting, "start");
    public void CompleteStart() => Transition(VmState.Starting, VmState.Running, "complete start of");
    public void BeginStop() => Transition(VmState.Running, VmState.Stopping, "stop");
    public void CompleteStop() => Transition(VmState.Stopping, VmState.Stopped, "complete stop of");

    public void ForceStop()
    {
        if (State == VmState.Stopped)
        {
            throw new InvalidVmStateException(Id, State, "force-stop");
        }

        State = VmState.Stopped;
    }

    public VmSnapshot TakeSnapshot(string snapshotName, DateTimeOffset takenAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(snapshotName);

        if (State is not (VmState.Stopped or VmState.Running))
        {
            throw new InvalidVmStateException(Id, State, "snapshot");
        }

        var snapshot = new VmSnapshot(snapshotName, takenAt);
        _snapshots.Add(snapshot);
        return snapshot;
    }

    public void EnsureCanBeDeleted()
    {
        if (State != VmState.Stopped)
        {
            throw new InvalidVmStateException(Id, State, "delete");
        }
    }

    public VmInfo ToInfo() =>
        new(Id, Name, CpuCores, MemoryMb, State, CreatedAt, _snapshots.ToArray());

    private void Transition(VmState from, VmState to, string action)
    {
        if (State != from)
        {
            throw new InvalidVmStateException(Id, State, action);
        }

        State = to;
    }
}