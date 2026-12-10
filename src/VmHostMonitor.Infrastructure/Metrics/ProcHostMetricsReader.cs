using VmHostMonitor.Core.Abstractions;
using VmHostMonitor.Core.Metrics;

namespace VmHostMonitor.Infrastructure.Metrics;

public sealed class ProcHostMetricsReader(TimeProvider timeProvider) : IHostMetricsReader
{
    private const string MemInfoPath = "/proc/meminfo";
    private const string LoadAveragePath = "/proc/loadavg";

    public async Task<HostMetrics> ReadAsync(CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsLinux())
        {
            throw new PlatformNotSupportedException(
                "Host metrics are read from /proc and are only available on Linux. Run the service in the Docker container.");
        }

        var memInfo = await File.ReadAllTextAsync(MemInfoPath, cancellationToken);
        var loadAverage = await File.ReadAllTextAsync(LoadAveragePath, cancellationToken);

        var (totalKb, availableKb) = ProcFileParser.ParseMemInfo(memInfo);
        var (load1, load5, load15) = ProcFileParser.ParseLoadAverage(loadAverage);

        var usedPercent = totalKb == 0
            ? 0
            : Math.Round((totalKb - availableKb) * 100.0 / totalKb, 1);

        return new HostMetrics(
            totalKb,
            availableKb,
            usedPercent,
            load1,
            load5,
            load15,
            Environment.ProcessorCount,
            timeProvider.GetUtcNow());
    }
}