using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VmHostMonitor.Core.Abstractions;
using VmHostMonitor.Core.Vms;

namespace VmHostMonitor.Infrastructure.Hypervisor;

public sealed class SimulatedHypervisorClient : IHypervisorClient
{
    private readonly ConcurrentDictionary<Guid, VmEntry> _vms = new();
    private readonly TimeProvider _timeProvider;
    private readonly SimulatedHypervisorOptions _options;
    private readonly ILogger<SimulatedHypervisorClient> _logger;

    public SimulatedHypervisorClient(
        TimeProvider timeProvider,
        IOptions<SimulatedHypervisorOptions> options,
        ILogger<SimulatedHypervisorClient> logger)
    {
        _timeProvider = timeProvider;
        _options = options.Value;
        _logger = logger;
    }

    public Task<VmInfo> CreateVmAsync(string name, int cpuCores, int memoryMb, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var vm = new VirtualMachine(name, cpuCores, memoryMb, _timeProvider.GetUtcNow());
        var entry = new VmEntry(vm);
        _vms[vm.Id] = entry;

        _logger.LogInformation(
            "Created VM {VmId} ({VmName}) with {CpuCores} vCPU and {MemoryMb} MB",
            vm.Id, vm.Name, cpuCores, memoryMb);

        return Task.FromResult(entry.ReadInfo());
    }

    public Task<IReadOnlyList<VmInfo>> ListVmsAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyList<VmInfo> vms = _vms.Values
            .Select(entry => entry.ReadInfo())
            .OrderBy(vm => vm.CreatedAt)
            .ToList();

        return Task.FromResult(vms);
    }

    public Task<VmInfo> GetVmAsync(Guid vmId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(GetEntry(vmId).ReadInfo());
    }

    public Task<VmInfo> StartVmAsync(Guid vmId, CancellationToken cancellationToken) =>
        RunExclusiveAsync(vmId, async entry =>
        {
            entry.Mutate(vm => vm.BeginStart());
            _logger.LogInformation("VM {VmId} is starting", vmId);

            await DelayOrRollBackAsync(entry, _options.BootDelay, cancellationToken);

            var info = entry.Mutate(vm =>
            {
                vm.CompleteStart();
                return vm.ToInfo();
            });

            _logger.LogInformation("VM {VmId} is running", vmId);
            return info;
        }, cancellationToken);

    public Task<VmInfo> StopVmAsync(Guid vmId, CancellationToken cancellationToken) =>
        RunExclusiveAsync(vmId, async entry =>
        {
            entry.Mutate(vm => vm.BeginStop());
            _logger.LogInformation("VM {VmId} is stopping", vmId);

            await DelayOrRollBackAsync(entry, _options.ShutdownDelay, cancellationToken);

            var info = entry.Mutate(vm =>
            {
                vm.CompleteStop();
                return vm.ToInfo();
            });

            _logger.LogInformation("VM {VmId} is stopped", vmId);
            return info;
        }, cancellationToken);

    public Task<VmInfo> ForceStopVmAsync(Guid vmId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Deliberately does NOT wait for the operation lock:
        // force-stop must work even if a start or stop is hanging.
        var info = GetEntry(vmId).Mutate(vm =>
        {
            vm.ForceStop();
            return vm.ToInfo();
        });

        _logger.LogWarning("VM {VmId} was force-stopped", vmId);
        return Task.FromResult(info);
    }

    public Task<VmSnapshot> CreateSnapshotAsync(Guid vmId, string snapshotName, CancellationToken cancellationToken) =>
        RunExclusiveAsync(vmId, entry =>
        {
            var snapshot = entry.Mutate(vm => vm.TakeSnapshot(snapshotName, _timeProvider.GetUtcNow()));
            _logger.LogInformation("Snapshot {SnapshotName} created for VM {VmId}", snapshotName, vmId);
            return Task.FromResult(snapshot);
        }, cancellationToken);

    public async Task DeleteVmAsync(Guid vmId, CancellationToken cancellationToken)
    {
        await RunExclusiveAsync(vmId, entry =>
        {
            entry.Mutate(vm => vm.EnsureCanBeDeleted());
            _vms.TryRemove(vmId, out _);
            _logger.LogInformation("VM {VmId} was deleted", vmId);
            return Task.FromResult(true);
        }, cancellationToken);
    }

    private VmEntry GetEntry(Guid vmId) =>
        _vms.TryGetValue(vmId, out var entry) ? entry : throw new VmNotFoundException(vmId);

    // Only one lifecycle operation may run on a VM at a time.
    // If one is already running, fail fast with 409 instead of queueing requests.
    private async Task<T> RunExclusiveAsync<T>(
        Guid vmId,
        Func<VmEntry, Task<T>> operation,
        CancellationToken cancellationToken)
    {
        var entry = GetEntry(vmId);

        if (!await entry.OperationLock.WaitAsync(TimeSpan.Zero, cancellationToken))
        {
            throw new VmOperationInProgressException(vmId);
        }

        try
        {
            return await operation(entry);
        }
        finally
        {
            entry.OperationLock.Release();
        }
    }

    // If the operation is cancelled midway (e.g. SIGTERM during boot),
    // never leave the VM stuck in Starting/Stopping.
    private async Task DelayOrRollBackAsync(VmEntry entry, TimeSpan delay, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(delay, _timeProvider, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            entry.Mutate(vm => vm.ForceStop());
            _logger.LogWarning(
                "Operation on VM {VmId} was cancelled; VM forced to Stopped to avoid a half-finished state",
                entry.Id);
            throw;
        }
    }

    private sealed class VmEntry(VirtualMachine vm)
    {
        private readonly Lock _stateLock = new();

        public Guid Id => vm.Id;

        public SemaphoreSlim OperationLock { get; } = new(1, 1);

        public VmInfo ReadInfo()
        {
            lock (_stateLock)
            {
                return vm.ToInfo();
            }
        }

        public void Mutate(Action<VirtualMachine> change)
        {
            lock (_stateLock)
            {
                change(vm);
            }
        }

        public T Mutate<T>(Func<VirtualMachine, T> change)
        {
            lock (_stateLock)
            {
                return change(vm);
            }
        }
    }
}