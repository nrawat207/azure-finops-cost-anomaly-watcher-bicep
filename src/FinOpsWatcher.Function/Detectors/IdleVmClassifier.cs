using FinOpsWatcher.Function.Models;
using FinOpsWatcher.Function.Options;

namespace FinOpsWatcher.Function.Detectors;

/// <summary>
/// Decides whether a VM is idle from its metric series. A VM is idle when average CPU, maximum CPU and
/// average network throughput are all under their thresholds. Coverage (points received / points expected)
/// sets the confidence. Idle VMs with less than 80% coverage are kept at Low confidence for the report only.
/// </summary>
public static class IdleVmClassifier
{
    public const double HighConfidenceCoverage = 0.95;
    public const double MinimumCoverage = 0.80;

    private const double SecondsPerHour = 3600;

    public static IdleVmVerdict? Classify(VmMetricSeries series, IdleVmOptions options)
    {
        // Without CPU data there is nothing to judge, so the VM is not reported.
        if (series.CpuAverage.Count == 0 || series.CpuMaximum.Count == 0)
        {
            return null;
        }

        var avgCpu = series.CpuAverage.Average();
        var maxCpu = series.CpuMaximum.Max();
        var avgNetwork = series.NetworkBytesPerHour.Count == 0
            ? 0
            : series.NetworkBytesPerHour.Sum() / (series.NetworkBytesPerHour.Count * SecondsPerHour);

        var idle = avgCpu < options.AvgCpuPercentThreshold
            && maxCpu < options.MaxCpuPercentThreshold
            && avgNetwork < options.NetworkBytesPerSecThreshold;
        if (!idle)
        {
            return null;
        }

        var expectedPoints = options.LookbackDays * 24;
        var coverage = Math.Min(1d, (double)series.CpuAverage.Count / expectedPoints);
        var confidence = coverage switch
        {
            >= HighConfidenceCoverage => FindingConfidence.High,
            >= MinimumCoverage => FindingConfidence.Medium,
            _ => FindingConfidence.Low,
        };

        return new IdleVmVerdict(confidence, avgCpu, maxCpu, avgNetwork, coverage);
    }
}
