namespace FinOpsWatcher.Function.Models;

/// <summary>Input passed to every detector for one scan run.</summary>
public sealed record ScanContext(
    string RunId,
    DateTimeOffset StartedUtc,
    IReadOnlyList<string> SubscriptionIds,
    bool DryRun);

/// <summary>A non-fatal error recorded during a scan (detector, pricing, or publishing failure).</summary>
public sealed record ScanError(string Source, string Message);

public sealed record ScanResult(
    string RunId,
    DateTimeOffset StartedUtc,
    TimeSpan Duration,
    int SubscriptionsScanned,
    IReadOnlyList<WasteFinding> Findings,
    IReadOnlyList<ScanError> Errors)
{
    public decimal TotalEstimatedMonthlySavingsUsd => Findings.Sum(f => f.EstimatedMonthlyCostUsd);
}
