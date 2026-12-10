using VmHostMonitor.Core.Vms;

namespace VmHostMonitor.UnitTests.Vms;

public class VirtualMachineTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    private static VirtualMachine CreateVm() => new("web-01", cpuCores: 2, memoryMb: 2048, createdAt: Now);

    [Fact]
    public void New_vm_starts_in_stopped_state()
    {
        var vm = CreateVm();

        Assert.Equal(VmState.Stopped, vm.State);
    }

    [Fact]
    public void Full_start_then_stop_cycle_moves_through_expected_states()
    {
        var vm = CreateVm();

        vm.BeginStart();
        Assert.Equal(VmState.Starting, vm.State);

        vm.CompleteStart();
        Assert.Equal(VmState.Running, vm.State);

        vm.BeginStop();
        Assert.Equal(VmState.Stopping, vm.State);

        vm.CompleteStop();
        Assert.Equal(VmState.Stopped, vm.State);
    }

    [Fact]
    public void Starting_a_running_vm_throws()
    {
        var vm = CreateVm();
        vm.BeginStart();
        vm.CompleteStart();

        var ex = Assert.Throws<InvalidVmStateException>(vm.BeginStart);

        Assert.Equal(VmState.Running, ex.CurrentState);
    }

    [Fact]
    public void Deleting_a_running_vm_throws()
    {
        var vm = CreateVm();
        vm.BeginStart();
        vm.CompleteStart();

        Assert.Throws<InvalidVmStateException>(vm.EnsureCanBeDeleted);
    }

    [Fact]
    public void Snapshot_is_not_allowed_while_starting()
    {
        var vm = CreateVm();
        vm.BeginStart();

        Assert.Throws<InvalidVmStateException>(() => vm.TakeSnapshot("before-update", Now));
    }

    [Fact]
    public void Force_stop_moves_running_vm_straight_to_stopped()
    {
        var vm = CreateVm();
        vm.BeginStart();
        vm.CompleteStart();

        vm.ForceStop();

        Assert.Equal(VmState.Stopped, vm.State);
    }

    [Fact]
    public void Snapshot_is_recorded_on_the_vm()
    {
        var vm = CreateVm();

        vm.TakeSnapshot("clean-install", Now);

        var snapshot = Assert.Single(vm.ToInfo().Snapshots);
        Assert.Equal("clean-install", snapshot.Name);
    }

    [Theory]
    [InlineData("", 2, 2048)]
    [InlineData("web-01", 0, 2048)]
    [InlineData("web-01", 2, 128)]
    public void Invalid_creation_arguments_are_rejected(string name, int cpuCores, int memoryMb)
    {
        Assert.ThrowsAny<ArgumentException>(() => new VirtualMachine(name, cpuCores, memoryMb, Now));
    }
}