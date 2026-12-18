namespace FinOpsWatcher.Function.Models;

/// <summary>Hourly Azure Monitor points for one VM over the lookback window. Missing points are omitted.</summary>
public sealed record VmMetricSeries(
    IReadOnlyList<double> CpuAverage,
    IReadOnlyList<double> CpuMaximum,
    IReadOnlyList<double> NetworkBytesPerHour);

/// <summary>Result of classifying a VM as idle.</summary>
public sealed record IdleVmVerdict(
    FindingConfidence Confidence,
    double AvgCpuPercent,
    double MaxCpuPercent,
    double AvgNetworkBytesPerSec,
    double Coverage);
