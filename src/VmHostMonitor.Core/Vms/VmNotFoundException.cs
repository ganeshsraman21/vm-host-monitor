namespace VmHostMonitor.Core.Vms;

public sealed class VmNotFoundException : Exception
{
    public VmNotFoundException(Guid vmId)
        : base($"VM '{vmId}' was not found.")
    {
        VmId = vmId;
    }

    public Guid VmId { get; }
}