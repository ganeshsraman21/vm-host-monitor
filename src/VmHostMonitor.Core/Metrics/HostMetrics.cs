namespace VmHostMonitor.Core.Metrics;

public sealed record HostMetrics(
    long MemoryTotalKb,
    long MemoryAvailableKb,
    double MemoryUsedPercent,
    double LoadAverage1Min,
    double LoadAverage5Min,
    double LoadAverage15Min,
    int ProcessorCount,
    DateTimeOffset CapturedAt);