using System.Collections.Concurrent;
using System.Diagnostics;
using FinOpsWatcher.Function.Abstractions;
using FinOpsWatcher.Function.Models;
using FinOpsWatcher.Function.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FinOpsWatcher.Function.Services;

/// <summary>
/// Runs one full scan: resolves subscriptions, runs detectors in parallel with per-detector isolation,
/// drops exempt resources, prices the findings and, unless dry-run, publishes and writes reports.
/// </summary>
public sealed class ScanOrchestrator(
    ISubscriptionResolver subscriptionResolver,
    IEnumerable<IWasteDetector> detectors,
    ICostEstimator costEstimator,
    IEnumerable<IFindingPublisher> publishers,
    IEnumerable<IReportWriter> reportWriters,
    IOptions<ScanOptions> scanOptions,
    TimeProvider timeProvider,
    ILogger<ScanOrchestrator> logger) : IScanOrchestrator
{
    public async Task<ScanResult> RunAsync(bool dryRun, CancellationToken cancellationToken)
    {
        var options = scanOptions.Value;
        var runId = Guid.NewGuid().ToString("N");
        var startedUtc = timeProvider.GetUtcNow();
        var stopwatch = Stopwatch.StartNew();

        var subscriptionIds = await subscriptionResolver.ResolveAsync(cancellationToken);
        var context = new ScanContext(runId, startedUtc, subscriptionIds, dryRun);

        logger.LogInformation("Scan {RunId} started: {SubscriptionCount} subscriptions, dryRun={DryRun}",
            runId, subscriptionIds.Count, dryRun);

        var detectorErrors = new ConcurrentBag<ScanError>();
        var enabled = SelectDetectors(options.EnabledDetectors);
        var detectorResults = await Task.WhenAll(
            enabled.Select(detector => RunDetectorAsync(detector, context, detectorErrors, cancellationToken)));

        var findings = detectorResults.SelectMany(f => f).ToList();
        var exemptCount = findings.RemoveAll(f => IsExempt(f, options.ExemptTagName));
        if (exemptCount > 0)
        {
            logger.LogInformation("Scan {RunId} excluded {ExemptCount} findings tagged '{TagName}'",
                runId, exemptCount, options.ExemptTagName);
        }

        // Errors list is shared with the result below so that publish/report failures are reported too.
        var errors = detectorErrors.ToList();
        findings = await EstimateCostsAsync(findings, errors, cancellationToken);

        var result = new ScanResult(
            runId,
            startedUtc,
            stopwatch.Elapsed,
            subscriptionIds.Count,
            findings,
            errors);

        if (dryRun)
        {
            logger.LogInformation("Scan {RunId} is a dry run: skipping publish and report write", runId);
        }
        else
        {
            await PublishAsync(result, errors, cancellationToken);
            await WriteReportsAsync(result, errors, cancellationToken);
        }

        logger.LogInformation(
            "Scan {RunId} completed in {DurationMs} ms: {FindingCount} findings, {SavingsUsd} USD/month estimated, {ErrorCount} errors",
            runId, stopwatch.ElapsedMilliseconds, findings.Count, result.TotalEstimatedMonthlySavingsUsd, errors.Count);

        return result;
    }

    private List<IWasteDetector> SelectDetectors(List<string> enabledDetectors)
    {
        var all = detectors.ToList();
        if (enabledDetectors.Count == 0)
        {
            return all;
        }

        return all.Where(d => enabledDetectors.Contains(d.Name, StringComparer.OrdinalIgnoreCase)).ToList();
    }

    private async Task<IReadOnlyList<WasteFinding>> RunDetectorAsync(
        IWasteDetector detector,
        ScanContext context,
        ConcurrentBag<ScanError> errors,
        CancellationToken cancellationToken)
    {
        try
        {
            return await detector.DetectAsync(context, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Detector {Detector} failed during scan {RunId}", detector.Name, context.RunId);
            errors.Add(new ScanError(detector.Name, ex.Message));
            return [];
        }
    }

    private async Task<List<WasteFinding>> EstimateCostsAsync(
        List<WasteFinding> findings,
        List<ScanError> errors,
        CancellationToken cancellationToken)
    {
        if (findings.Count == 0)
        {
            return findings;
        }

        try
        {
            return (await costEstimator.EstimateAsync(findings, cancellationToken)).ToList();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Cost estimation failed; findings reported without prices");
            errors.Add(new ScanError("CostEstimator", ex.Message));
            return findings;
        }
    }

    private async Task PublishAsync(ScanResult result, List<ScanError> errors, CancellationToken cancellationToken)
    {
        foreach (var publisher in publishers)
        {
            try
            {
                await publisher.PublishAsync(result, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Publisher {Publisher} failed for scan {RunId}", publisher.GetType().Name, result.RunId);
                errors.Add(new ScanError(publisher.GetType().Name, ex.Message));
            }
        }
    }

    private async Task WriteReportsAsync(ScanResult result, List<ScanError> errors, CancellationToken cancellationToken)
    {
        foreach (var writer in reportWriters)
        {
            try
            {
                await writer.WriteAsync(result, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Report writer {Writer} failed for scan {RunId}", writer.GetType().Name, result.RunId);
                errors.Add(new ScanError(writer.GetType().Name, ex.Message));
            }
        }
    }

    private static bool IsExempt(WasteFinding finding, string exemptTagName) =>
        finding.Tags.Keys.Any(key => string.Equals(key, exemptTagName, StringComparison.OrdinalIgnoreCase));
}
