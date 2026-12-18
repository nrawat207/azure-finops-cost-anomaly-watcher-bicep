using System.Globalization;
using FinOpsWatcher.Function.Abstractions;
using FinOpsWatcher.Function.Models;
using Microsoft.ApplicationInsights;

namespace FinOpsWatcher.Function.Publishing;

/// <summary>Emits one <c>FinOpsFinding</c> event per finding plus one <c>FinOpsScanSummary</c> event per run.</summary>
public sealed class AppInsightsFindingPublisher(TelemetryClient telemetryClient) : IFindingPublisher
{
    public const string FindingEventName = "FinOpsFinding";
    public const string SummaryEventName = "FinOpsScanSummary";

    public Task PublishAsync(ScanResult result, CancellationToken cancellationToken)
    {
        foreach (var finding in result.Findings)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Tags are deliberately not sent: they can contain owner or cost-center data.
            // Numbers are sent as invariant strings because AI SDK 3.x has no numeric
            // measurement overload; KQL reads them with todouble(customDimensions.x).
            var properties = new Dictionary<string, string>
            {
                ["runId"] = result.RunId,
                ["findingId"] = finding.Id,
                ["category"] = finding.Category.ToString(),
                ["resourceType"] = finding.ResourceType,
                ["name"] = finding.Name,
                ["subscriptionId"] = finding.SubscriptionId,
                ["resourceGroup"] = finding.ResourceGroup,
                ["location"] = finding.Location,
                ["skuOrSize"] = finding.SkuOrSize ?? string.Empty,
                ["confidence"] = finding.Confidence.ToString(),
                ["costSource"] = finding.CostSource ?? CostSources.None,
                ["reason"] = finding.Reason,
                ["estimatedMonthlyCostUsd"] = finding.EstimatedMonthlyCostUsd.ToString("0.00", CultureInfo.InvariantCulture)
            };
            telemetryClient.TrackEvent(FindingEventName, properties);
        }

        var summary = new Dictionary<string, string>
        {
            ["runId"] = result.RunId,
            ["findingCount"] = result.Findings.Count.ToString(CultureInfo.InvariantCulture),
            ["totalEstimatedMonthlySavingsUsd"] = result.TotalEstimatedMonthlySavingsUsd.ToString("0.00", CultureInfo.InvariantCulture),
            ["errorCount"] = result.Errors.Count.ToString(CultureInfo.InvariantCulture),
            ["subscriptionsScanned"] = result.SubscriptionsScanned.ToString(CultureInfo.InvariantCulture),
            ["durationSeconds"] = result.Duration.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture)
        };
        telemetryClient.TrackEvent(SummaryEventName, summary);

        return Task.CompletedTask;
    }
}
