using FinOpsWatcher.Function.Models;

namespace FinOpsWatcher.Function.Abstractions;

/// <summary>Finds one category of cost-leaking resources. Adding a detector = one class plus one DI registration.</summary>
public interface IWasteDetector
{
    string Name { get; }

    Task<IReadOnlyList<WasteFinding>> DetectAsync(ScanContext context, CancellationToken cancellationToken);
}

/// <summary>Fills in <see cref="WasteFinding.EstimatedMonthlyCostUsd"/> for each finding.</summary>
public interface ICostEstimator
{
    Task<IReadOnlyList<WasteFinding>> EstimateAsync(IReadOnlyList<WasteFinding> findings, CancellationToken cancellationToken);
}

/// <summary>Sends scan results to a notification channel (for example App Insights or Teams).</summary>
public interface IFindingPublisher
{
    Task PublishAsync(ScanResult result, CancellationToken cancellationToken);
}

/// <summary>Persists a scan report (for example JSON and CSV in blob storage).</summary>
public interface IReportWriter
{
    Task WriteAsync(ScanResult result, CancellationToken cancellationToken);
}

/// <summary>Resolves the subscriptions to scan.</summary>
public interface ISubscriptionResolver
{
    Task<IReadOnlyList<string>> ResolveAsync(CancellationToken cancellationToken);
}

public interface IScanOrchestrator
{
    Task<ScanResult> RunAsync(bool dryRun, CancellationToken cancellationToken);
}
