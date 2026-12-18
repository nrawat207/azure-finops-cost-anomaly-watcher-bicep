using FinOpsWatcher.Function.Models;
using FinOpsWatcher.Function.Options;

namespace FinOpsWatcher.Function.Abstractions;

/// <summary>Reads the hourly utilisation metrics needed to judge whether a VM is idle.</summary>
public interface IVmMetricsClient
{
    Task<VmMetricSeries> GetSeriesAsync(string resourceId, IdleVmOptions options, CancellationToken cancellationToken);
}
