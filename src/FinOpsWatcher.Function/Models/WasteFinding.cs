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
    int? SizeGb = null);
