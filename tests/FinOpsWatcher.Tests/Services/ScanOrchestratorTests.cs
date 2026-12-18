using FinOpsWatcher.Function.Abstractions;
using FinOpsWatcher.Function.Models;
using FinOpsWatcher.Function.Options;
using FinOpsWatcher.Function.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace FinOpsWatcher.Tests.Services;

public sealed class ScanOrchestratorTests
{
    [Fact]
    public async Task RunAsyncKeepsOtherFindingsAndRecordsErrorWhenOneDetectorThrows()
    {
        var failing = CreateDetector("failing-detector");
        failing.DetectAsync(Arg.Any<ScanContext>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<IReadOnlyList<WasteFinding>>(new InvalidOperationException("ARG down")));
        var healthy = CreateDetector("healthy-detector", Finding("disk-1"));

        var orchestrator = CreateOrchestrator([failing, healthy]);

        var result = await orchestrator.RunAsync(dryRun: true, CancellationToken.None);

        result.Findings.Should().ContainSingle().Which.Id.Should().Be("disk-1");
        result.Errors.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new ScanError("failing-detector", "ARG down"));
    }

    [Fact]
    public async Task RunAsyncDropsFindingsCarryingExemptTagCaseInsensitively()
    {
        var exempt = Finding("exempt-disk", new Dictionary<string, string> { ["FinOps-Exempt"] = "true" });
        var detector = CreateDetector("disk", exempt, Finding("billable-disk"));

        var orchestrator = CreateOrchestrator([detector]);

        var result = await orchestrator.RunAsync(dryRun: true, CancellationToken.None);

        result.Findings.Select(f => f.Id).Should().BeEquivalentTo(["billable-disk"]);
    }

    [Fact]
    public async Task RunAsyncInDryRunDoesNotPublishOrWriteReports()
    {
        var publisher = Substitute.For<IFindingPublisher>();
        var writer = Substitute.For<IReportWriter>();
        var orchestrator = CreateOrchestrator(
            [CreateDetector("disk", Finding("disk-1"))],
            publishers: [publisher],
            reportWriters: [writer]);

        await orchestrator.RunAsync(dryRun: true, CancellationToken.None);

        await publisher.DidNotReceive().PublishAsync(Arg.Any<ScanResult>(), Arg.Any<CancellationToken>());
        await writer.DidNotReceive().WriteAsync(Arg.Any<ScanResult>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RunAsyncRecordsErrorAndStillWritesReportsWhenPublisherFails()
    {
        var failingPublisher = Substitute.For<IFindingPublisher>();
        failingPublisher.PublishAsync(Arg.Any<ScanResult>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("Teams 500")));
        var writer = Substitute.For<IReportWriter>();
        var orchestrator = CreateOrchestrator(
            [CreateDetector("disk", Finding("disk-1"))],
            publishers: [failingPublisher],
            reportWriters: [writer]);

        var result = await orchestrator.RunAsync(dryRun: false, CancellationToken.None);

        result.Errors.Should().ContainSingle(e => e.Message == "Teams 500");
        await writer.Received(1).WriteAsync(Arg.Is<ScanResult>(r => r.Findings.Count == 1), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RunAsyncKeepsFindingsUnpricedWhenCostEstimatorThrows()
    {
        var estimator = Substitute.For<ICostEstimator>();
        estimator.EstimateAsync(Arg.Any<IReadOnlyList<WasteFinding>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<IReadOnlyList<WasteFinding>>(new HttpRequestException("pricing down")));
        var orchestrator = CreateOrchestrator([CreateDetector("disk", Finding("disk-1"))], estimator: estimator);

        var result = await orchestrator.RunAsync(dryRun: true, CancellationToken.None);

        result.Findings.Should().ContainSingle().Which.Id.Should().Be("disk-1");
        result.Errors.Should().ContainSingle(e => e.Source == "CostEstimator" && e.Message == "pricing down");
    }

    [Fact]
    public async Task RunAsyncRunsOnlyDetectorsListedInEnabledDetectors()
    {
        var enabled = CreateDetector("disk", Finding("disk-1"));
        var disabled = CreateDetector("nic", Finding("nic-1"));
        var orchestrator = CreateOrchestrator(
            [enabled, disabled],
            scanOptions: new ScanOptions { EnabledDetectors = ["DISK"] });

        var result = await orchestrator.RunAsync(dryRun: true, CancellationToken.None);

        result.Findings.Select(f => f.Id).Should().BeEquivalentTo(["disk-1"]);
        await disabled.DidNotReceive().DetectAsync(Arg.Any<ScanContext>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RunAsyncSkipsPricingWhenNoFindingsAreDetected()
    {
        var estimator = Substitute.For<ICostEstimator>();
        var orchestrator = CreateOrchestrator([CreateDetector("disk")], estimator: estimator);

        var result = await orchestrator.RunAsync(dryRun: true, CancellationToken.None);

        result.Findings.Should().BeEmpty();
        await estimator.DidNotReceive().EstimateAsync(Arg.Any<IReadOnlyList<WasteFinding>>(), Arg.Any<CancellationToken>());
    }

    private static IWasteDetector CreateDetector(string name, params WasteFinding[] findings)
    {
        var detector = Substitute.For<IWasteDetector>();
        detector.Name.Returns(name);
        detector.DetectAsync(Arg.Any<ScanContext>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<WasteFinding>>(findings));
        return detector;
    }

    private static WasteFinding Finding(string id, IReadOnlyDictionary<string, string>? tags = null) => new(
        Id: id,
        Name: id,
        ResourceType: "Microsoft.Compute/disks",
        Category: WasteCategory.OrphanedDisk,
        SubscriptionId: "00000000-0000-0000-0000-000000000001",
        ResourceGroup: "rg-test",
        Location: "westeurope",
        SkuOrSize: "Premium_LRS",
        AgeDays: 30,
        EstimatedMonthlyCostUsd: 0m,
        Confidence: FindingConfidence.High,
        Reason: "Unattached disk",
        Tags: tags ?? new Dictionary<string, string>(),
        Recommendation: "Delete the disk after taking a snapshot");

    private static ScanOrchestrator CreateOrchestrator(
        IEnumerable<IWasteDetector> detectors,
        IEnumerable<IFindingPublisher>? publishers = null,
        IEnumerable<IReportWriter>? reportWriters = null,
        ICostEstimator? estimator = null,
        ScanOptions? scanOptions = null)
    {
        var resolver = Substitute.For<ISubscriptionResolver>();
        resolver.ResolveAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<string>>(["00000000-0000-0000-0000-000000000001"]));

        if (estimator is null)
        {
            estimator = Substitute.For<ICostEstimator>();
            estimator.EstimateAsync(Arg.Any<IReadOnlyList<WasteFinding>>(), Arg.Any<CancellationToken>())
                .Returns(call => Task.FromResult(call.Arg<IReadOnlyList<WasteFinding>>()));
        }

        return new ScanOrchestrator(
            resolver,
            detectors,
            estimator,
            publishers ?? [],
            reportWriters ?? [],
            Microsoft.Extensions.Options.Options.Create(scanOptions ?? new ScanOptions()),
            TimeProvider.System,
            NullLogger<ScanOrchestrator>.Instance);
    }
}
