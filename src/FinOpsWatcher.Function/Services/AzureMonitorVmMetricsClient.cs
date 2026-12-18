using Azure.Monitor.Query;
using Azure.Monitor.Query.Models;
using FinOpsWatcher.Function.Abstractions;
using FinOpsWatcher.Function.Models;
using FinOpsWatcher.Function.Options;

namespace FinOpsWatcher.Function.Services;

/// <summary>Reads hourly VM metrics from Azure Monitor. The SDK retries 429 and 503 responses with back-off.</summary>
public sealed class AzureMonitorVmMetricsClient(MetricsQueryClient client) : IVmMetricsClient
{
    internal const string CpuMetric = "Percentage CPU";
    internal const string NetworkInMetric = "Network In Total";
    internal const string NetworkOutMetric = "Network Out Total";

    public async Task<VmMetricSeries> GetSeriesAsync(string resourceId, IdleVmOptions options, CancellationToken cancellationToken)
    {
        var end = DateTimeOffset.UtcNow;
        var queryOptions = new MetricsQueryOptions
        {
            TimeRange = new QueryTimeRange(end.AddDays(-options.LookbackDays), end),
            Granularity = TimeSpan.FromHours(1),
        };
        queryOptions.Aggregations.Add(MetricAggregationType.Average);
        queryOptions.Aggregations.Add(MetricAggregationType.Maximum);
        queryOptions.Aggregations.Add(MetricAggregationType.Total);

        var response = await client.QueryResourceAsync(
            resourceId,
            [CpuMetric, NetworkInMetric, NetworkOutMetric],
            queryOptions,
            cancellationToken);

        var metrics = response.Value.Metrics.ToDictionary(metric => metric.Name, StringComparer.OrdinalIgnoreCase);
        metrics.TryGetValue(CpuMetric, out var cpu);
        metrics.TryGetValue(NetworkInMetric, out var networkIn);
        metrics.TryGetValue(NetworkOutMetric, out var networkOut);

        // Network in and out are summed per hour so each hour counts once in the average.
        var networkByHour = new Dictionary<DateTimeOffset, double>();
        foreach (var value in ValuesOf(networkIn).Concat(ValuesOf(networkOut)))
        {
            if (value.Total is { } total)
            {
                networkByHour[value.TimeStamp] = networkByHour.GetValueOrDefault(value.TimeStamp) + total;
            }
        }

        return new VmMetricSeries(
            ValuesOf(cpu).Where(v => v.Average is not null).Select(v => v.Average!.Value).ToList(),
            ValuesOf(cpu).Where(v => v.Maximum is not null).Select(v => v.Maximum!.Value).ToList(),
            networkByHour.Values.ToList());
    }

    private static IEnumerable<MetricValue> ValuesOf(MetricResult? metric) =>
        metric?.TimeSeries.SelectMany(series => series.Values) ?? [];
}
