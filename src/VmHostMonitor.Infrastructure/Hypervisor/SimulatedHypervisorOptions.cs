namespace VmHostMonitor.Infrastructure.Hypervisor;

public sealed class SimulatedHypervisorOptions
{
    public const string SectionName = "SimulatedHypervisor";

    public TimeSpan BootDelay { get; set; } = TimeSpan.FromSeconds(3);
    public TimeSpan ShutdownDelay { get; set; } = TimeSpan.FromSeconds(2);
}