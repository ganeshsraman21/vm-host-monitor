using System.Globalization;

namespace VmHostMonitor.Infrastructure.Metrics;

public static class ProcFileParser
{
    // Example line: "MemTotal:       16318892 kB"
    public static (long TotalKb, long AvailableKb) ParseMemInfo(string content)
    {
        long? total = null;
        long? available = null;

        foreach (var line in content.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.StartsWith("MemTotal:", StringComparison.Ordinal))
            {
                total = ParseKilobytes(line);
            }
            else if (line.StartsWith("MemAvailable:", StringComparison.Ordinal))
            {
                available = ParseKilobytes(line);
            }
        }

        if (total is null || available is null)
        {
            throw new FormatException("/proc/meminfo is missing MemTotal or MemAvailable.");
        }

        return (total.Value, available.Value);
    }

    // Example content: "0.52 0.48 0.40 1/234 5678"
    public static (double OneMinute, double FiveMinutes, double FifteenMinutes) ParseLoadAverage(string content)
    {
        var parts = content.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length < 3)
        {
            throw new FormatException("/proc/loadavg has an unexpected format.");
        }

        return (ParseDouble(parts[0]), ParseDouble(parts[1]), ParseDouble(parts[2]));
    }

    private static long ParseKilobytes(string line)
    {
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return long.Parse(parts[1], CultureInfo.InvariantCulture);
    }

    private static double ParseDouble(string value) =>
        double.Parse(value, CultureInfo.InvariantCulture);
}