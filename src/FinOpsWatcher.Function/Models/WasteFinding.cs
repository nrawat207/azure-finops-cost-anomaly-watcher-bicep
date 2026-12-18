namespace FinOpsWatcher.Function.Models;

public enum WasteCategory
{
    OrphanedDisk,
    OrphanedPublicIp,
    OrphanedNic,
    StoppedNotDeallocatedVm,
    IdleVm
}

public enum FindingConfidence
{
    Low,
    Medium,
    High
}

/// <summary>A single cost-leaking resource found by a detector.</summary>
/// <param name="EstimatedMonthlyCostUsd">Zero until the cost estimator has priced the finding.</param>
/// <param name="SizeGb">Disk size in GB, when known. Used by the cost estimator.</param>
/// <param name="CostSource">How <see cref="EstimatedMonthlyCostUsd"/> was produced; one of <see cref="CostSources"/>.</param>
public sealed record WasteFinding(
    string Id,
    string Name,
    string ResourceType,
    WasteCategory Category,
    string SubscriptionId,
    string ResourceGroup,
    string Location,
    string? SkuOrSize,
    int? AgeDays,
    decimal EstimatedMonthlyCostUsd,
    FindingConfidence Confidence,
    string Reason,
    IReadOnlyDictionary<string, string> Tags,
    string Recommendation,
    int? SizeGb = null,
    string? CostSource = null);

public static class CostSources
{
    /// <summary>Price taken from the Azure Retail Prices API.</summary>
    public const string RetailApi = "RetailApi";

    /// <summary>Price taken from the bundled approximate table.</summary>
    public const string Fallback = "Fallback";

    /// <summary>No price applies (for example NICs), or none could be found.</summary>
    public const string None = "None";
}
