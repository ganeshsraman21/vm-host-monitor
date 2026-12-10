namespace VmHostMonitor.Core.Vms;

public sealed class VmOperationInProgressException : Exception
{
    public VmOperationInProgressException(Guid vmId)
        : base($"Another operation is already in progress on VM '{vmId}'. Try again shortly.")
    {
        VmId = vmId;
    }

    public Guid VmId { get; }
}