using System.Text.Json;
using Azure;
using FinOpsWatcher.Function.Abstractions;
using FinOpsWatcher.Function.Detectors;
using FinOpsWatcher.Function.Models;
using FinOpsWatcher.Function.Options;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace FinOpsWatcher.Tests.Detectors;

public sealed class IdleVmDetectorTests
{
    private static readonly ScanContext Context = new("run-1", DateTimeOffset.UtcNow, ["sub-1"], DryRun: true);
    private static readonly VmMetricSeries IdleSeries = new(
        Enumerable.Repeat(1d, 168).ToList(),
        Enumerable.Repeat(2d, 168).ToList(),
        Enumerable.Repeat(0d, 168).ToList());

    [Fact]
    public async Task DetectSkipsProdTaggedVmsWhenConfigured()
    {
        var metrics = Substitute.For<IVmMetricsClient>();
        var detector = CreateDetector(
            [Row("""{"id":"vm-prod","name":"vm-prod","tags":{"environment":"Prod"}}""")],
            metrics,
            new IdleVmOptions { SkipProdTagged = true });

        var findings = await detector.DetectAsync(Context, TestContext.Current.CancellationToken);

        findings.Should().BeEmpty();
        await metrics.DidNotReceiveWithAnyArgs().GetSeriesAsync(default!, default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task DetectIsolatesMetricsFailureToTheAffectedVm()
    {
        var metrics = Substitute.For<IVmMetricsClient>();
        metrics.GetSeriesAsync("vm-bad", Arg.Any<IdleVmOptions>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<VmMetricSeries>(new RequestFailedException("throttled")));
        metrics.GetSeriesAsync("vm-good", Arg.Any<IdleVmOptions>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(IdleSeries));

        var detector = CreateDetector(
            [Row("""{"id":"vm-bad","name":"vm-bad"}"""), Row("""{"id":"vm-good","name":"vm-good","vmSize":"Standard_B2s"}""")],
            metrics,
            new IdleVmOptions());

        var finding = (await detector.DetectAsync(Context, TestContext.Current.CancellationToken)).Should().ContainSingle().Subject;

        finding.Id.Should().Be("vm-good");
        finding.Category.Should().Be(WasteCategory.IdleVm);
        finding.EstimatedMonthlyCostUsd.Should().Be(0m);
    }

    private static IdleVmDetector CreateDetector(IReadOnlyList<JsonElement> rows, IVmMetricsClient metrics, IdleVmOptions idleOptions)
    {
        var argClient = Substitute.For<IArgClient>();
        argClient.QueryAsync(Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(rows));

        var scanOptions = new ScanOptions { IdleVm = idleOptions };
        return new IdleVmDetector(
            argClient,
            metrics,
            Microsoft.Extensions.Options.Options.Create(scanOptions),
            NullLogger<IdleVmDetector>.Instance);
    }

    private static JsonElement Row(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
