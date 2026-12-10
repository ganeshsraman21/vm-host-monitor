using VmHostMonitor.Core.Metrics;

namespace VmHostMonitor.Core.Abstractions;

public interface IHostMetricsReader
{
    Task<HostMetrics> ReadAsync(CancellationToken cancellationToken);
}