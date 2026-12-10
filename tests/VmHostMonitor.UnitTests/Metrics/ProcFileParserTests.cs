using VmHostMonitor.Infrastructure.Metrics;

namespace VmHostMonitor.UnitTests.Metrics;

public class ProcFileParserTests
{
    private const string SampleMemInfo = """
        MemTotal:        8135456 kB
        MemFree:         1234567 kB
        MemAvailable:    4067728 kB
        Buffers:          123456 kB
        """;

    [Fact]
    public void ParseMemInfo_reads_total_and_available_memory()
    {
        var (totalKb, availableKb) = ProcFileParser.ParseMemInfo(SampleMemInfo);

        Assert.Equal(8135456, totalKb);
        Assert.Equal(4067728, availableKb);
    }

    [Fact]
    public void ParseMemInfo_throws_when_required_fields_are_missing()
    {
        Assert.Throws<FormatException>(() => ProcFileParser.ParseMemInfo("MemFree: 100 kB"));
    }

    [Fact]
    public void ParseLoadAverage_reads_the_three_load_values()
    {
        var (one, five, fifteen) = ProcFileParser.ParseLoadAverage("0.52 0.48 0.40 1/234 5678\n");

        Assert.Equal(0.52, one);
        Assert.Equal(0.48, five);
        Assert.Equal(0.40, fifteen);
    }

    [Fact]
    public void ParseLoadAverage_throws_on_malformed_content()
    {
        Assert.Throws<FormatException>(() => ProcFileParser.ParseLoadAverage("garbage"));
    }
}