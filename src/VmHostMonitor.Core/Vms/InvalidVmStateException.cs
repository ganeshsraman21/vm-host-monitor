namespace VmHostMonitor.Core.Vms;

public sealed class InvalidVmStateException : Exception
{
    public InvalidVmStateException(Guid vmId, VmState currentState, string attemptedAction)
        : base($"Cannot {attemptedAction} VM '{vmId}' while it is {currentState}.")
    {
        VmId = vmId;
        CurrentState = currentState;
        AttemptedAction = attemptedAction;
    }

    public Guid VmId { get; }
    public VmState CurrentState { get; }
    public string AttemptedAction { get; }
}