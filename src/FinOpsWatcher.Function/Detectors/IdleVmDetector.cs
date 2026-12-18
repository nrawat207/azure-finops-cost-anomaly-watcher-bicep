using System.Collections.Concurrent;
using System.Text.Json;
using Azure;
using FinOpsWatcher.Function.Abstractions;
using FinOpsWatcher.Function.Models;
using FinOpsWatcher.Function.Options;
using FinOpsWatcher.Function.Queries;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FinOpsWatcher.Function.Detectors;

/// <summary>Finds running VMs whose CPU and network stay under the idle thresholds over the lookback window.</summary>
public sealed class IdleVmDetector(
    IArgClient argClient,
    IVmMetricsClient metricsClient,
    IOptions<ScanOptions> scanOptions,
    ILogger<IdleVmDetector> logger) : IWasteDetector
{
    public string Name => "idle-vms";

    public async Task<IReadOnlyList<WasteFinding>> DetectAsync(ScanContext context, CancellationToken cancellationToken)
    {
        var options = scanOptions.Value.IdleVm;
        var rows = await argClient.QueryAsync(KqlQueries.Load(KqlQueries.RunningVms), context.SubscriptionIds, cancellationToken);
        var candidates = rows.Where(row => !(options.SkipProdTagged && IsProd(row))).ToList();

        var findings = new ConcurrentBag<WasteFinding>();
        await Parallel.ForEachAsync(
            candidates,
            new ParallelOptions { MaxDegreeOfParallelism = options.MaxConcurrency, CancellationToken = cancellationToken },
            async (row, ct) =>
            {
                var finding = await EvaluateAsync(row, options, ct);
                if (finding is not null)
                {
                    findings.Add(finding);
                }
            });

        return [.. findings];
    }

    private async Task<WasteFinding?> EvaluateAsync(JsonElement row, IdleVmOptions options, CancellationToken cancellationToken)
    {
        var resourceId = row.Text("id") ?? string.Empty;
        try
        {
            var series = await metricsClient.GetSeriesAsync(resourceId, options, cancellationToken);
            var verdict = IdleVmClassifier.Classify(series, options);
            return verdict is null ? null : ToFinding(row, verdict, options);
        }
        catch (RequestFailedException ex)
        {
            // One VM with failing metrics must not fail the whole scan.
            logger.LogWarning(ex, "Metrics query failed for {ResourceId}; skipping this VM.", resourceId);
            return null;
        }
    }

    private static WasteFinding ToFinding(JsonElement row, IdleVmVerdict verdict, IdleVmOptions options) =>
        ArgWasteDetector.CreateFinding(
            row,
            WasteCategory.IdleVm,
            "microsoft.compute/virtualmachines",
            row.Text("vmSize"),
            ageDays: null,
            sizeGb: null,
            verdict.Confidence,
            $"Average CPU {verdict.AvgCpuPercent:0.0}% and maximum CPU {verdict.MaxCpuPercent:0.0}% over {options.LookbackDays} days; " +
            $"average network {verdict.AvgNetworkBytesPerSec:0} B/s. Metric coverage {verdict.Coverage:P0}.",
            "Rightsize / deallocate / schedule shutdown");

    private static bool IsProd(JsonElement row) =>
        row.Tags().TryGetValue("environment", out var environment)
        && string.Equals(environment, "prod", StringComparison.OrdinalIgnoreCase);
}
