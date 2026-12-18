using System.Text.Json;
using FinOpsWatcher.Function.Abstractions;
using FinOpsWatcher.Function.Models;
using FinOpsWatcher.Function.Queries;

namespace FinOpsWatcher.Function.Detectors;

/// <summary>Runs one Resource Graph query and maps each returned row to a finding. Subclasses only map rows.</summary>
public abstract class ArgWasteDetector(IArgClient argClient, string kqlFileName) : IWasteDetector
{
    public abstract string Name { get; }

    public async Task<IReadOnlyList<WasteFinding>> DetectAsync(ScanContext context, CancellationToken cancellationToken)
    {
        var rows = await argClient.QueryAsync(KqlQueries.Load(kqlFileName), context.SubscriptionIds, cancellationToken);

        var findings = new List<WasteFinding>(rows.Count);
        foreach (var row in rows)
        {
            var finding = Map(row);
            if (finding is not null)
            {
                findings.Add(finding);
            }
        }

        return findings;
    }

    /// <summary>Returns null when the row should not be reported.</summary>
    protected abstract WasteFinding? Map(JsonElement row);

    protected static WasteFinding CreateFinding(
        JsonElement row,
        WasteCategory category,
        string resourceType,
        string? skuOrSize,
        int? ageDays,
        int? sizeGb,
        FindingConfidence confidence,
        string reason,
        string recommendation) =>
        new(
            Id: row.Text("id") ?? string.Empty,
            Name: row.Text("name") ?? string.Empty,
            ResourceType: resourceType,
            Category: category,
            SubscriptionId: row.Text("subscriptionId") ?? string.Empty,
            ResourceGroup: row.Text("resourceGroup") ?? string.Empty,
            Location: row.Text("location") ?? string.Empty,
            SkuOrSize: skuOrSize,
            AgeDays: ageDays,
            EstimatedMonthlyCostUsd: 0m,
            Confidence: confidence,
            Reason: reason,
            Tags: row.Tags(),
            Recommendation: recommendation,
            SizeGb: sizeGb);
}
