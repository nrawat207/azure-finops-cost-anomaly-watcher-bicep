using FinOpsWatcher.Function.Detectors;
using FinOpsWatcher.Function.Models;
using FinOpsWatcher.Function.Options;
using FluentAssertions;
using Xunit;

namespace FinOpsWatcher.Tests.Detectors;

public sealed class IdleVmClassifierTests
{
    private static readonly IdleVmOptions Options = new();
    private const int FullLookbackHours = 7 * 24;

    [Fact]
    public void ClassifyReportsQuietVmWithFullCoverageAsHighConfidence()
    {
        var verdict = IdleVmClassifier.Classify(Series(FullLookbackHours, cpuAvg: 1, cpuMax: 3, networkPerHour: 0), Options);

        verdict.Should().NotBeNull();
        verdict!.Confidence.Should().Be(FindingConfidence.High);
        verdict.Coverage.Should().Be(1d);
    }

    [Fact]
    public void ClassifyReturnsNullWhenAverageCpuIsAboveThreshold()
    {
        IdleVmClassifier.Classify(Series(FullLookbackHours, cpuAvg: 30, cpuMax: 40, networkPerHour: 0), Options)
            .Should().BeNull();
    }

    [Fact]
    public void ClassifyReturnsNullForBurstyVmWhoseMaximumCpuIsHigh()
    {
        IdleVmClassifier.Classify(Series(FullLookbackHours, cpuAvg: 2, cpuMax: 50, networkPerHour: 0), Options)
            .Should().BeNull();
    }

    [Fact]
    public void ClassifyReturnsNullWhenNetworkAverageIsAboveThreshold()
    {
        // 4 MB per hour is about 1,111 B/s, which is above the 1,000 B/s threshold.
        IdleVmClassifier.Classify(Series(FullLookbackHours, cpuAvg: 1, cpuMax: 2, networkPerHour: 4_000_000), Options)
            .Should().BeNull();
    }

    [Fact]
    public void ClassifyReturnsNullWithoutCpuData()
    {
        IdleVmClassifier.Classify(new VmMetricSeries([], [], []), Options).Should().BeNull();
    }

    [Fact]
    public void ClassifyGivesMediumConfidenceBetweenEightyAndNinetyFivePercentCoverage()
    {
        var verdict = IdleVmClassifier.Classify(Series(150, cpuAvg: 1, cpuMax: 2, networkPerHour: 0), Options);

        verdict!.Confidence.Should().Be(FindingConfidence.Medium);
    }

    [Fact]
    public void ClassifyGivesLowConfidenceBelowEightyPercentCoverage()
    {
        var verdict = IdleVmClassifier.Classify(Series(100, cpuAvg: 1, cpuMax: 2, networkPerHour: 0), Options);

        verdict!.Confidence.Should().Be(FindingConfidence.Low);
    }

    private static VmMetricSeries Series(int points, double cpuAvg, double cpuMax, double networkPerHour) =>
        new(
            Enumerable.Repeat(cpuAvg, points).ToList(),
            Enumerable.Repeat(cpuMax, points).ToList(),
            Enumerable.Repeat(networkPerHour, points).ToList());
}
