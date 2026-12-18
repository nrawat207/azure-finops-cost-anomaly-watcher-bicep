using System.Text.Json;
using FinOpsWatcher.Function.Abstractions;
using FinOpsWatcher.Function.Detectors;
using FinOpsWatcher.Function.Models;
using FinOpsWatcher.Function.Options;
using FinOpsWatcher.Function.Queries;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace FinOpsWatcher.Tests.Detectors;

public sealed class ArgDetectorTests
{
    private static readonly ScanContext Context = new("run-1", DateTimeOffset.UtcNow, ["sub-1"], DryRun: true);

    [Fact]
    public async Task OrphanedDiskDetectorExcludesDisksYoungerThanMinimumAge()
    {
        var detector = CreateDiskDetector(Row("""{"id":"d1","ageDays":3,"skuName":"Premium_LRS","sizeGb":128}"""));

        var findings = await detector.DetectAsync(Context, CancellationToken.None);

        findings.Should().BeEmpty();
    }

    [Fact]
    public async Task OrphanedDiskDetectorReportsOldDiskWithHighConfidenceAndSize()
    {
        var detector = CreateDiskDetector(Row("""{"id":"d1","name":"disk-1","ageDays":10,"skuName":"Premium_LRS","sizeGb":128}"""));

        var finding = (await detector.DetectAsync(Context, CancellationToken.None)).Should().ContainSingle().Subject;

        finding.ResourceType.Should().Be("microsoft.compute/disks");
        finding.Confidence.Should().Be(FindingConfidence.High);
        finding.SizeGb.Should().Be(128);
        finding.SkuOrSize.Should().Be("Premium_LRS");
        finding.AgeDays.Should().Be(10);
    }

    [Fact]
    public async Task OrphanedDiskDetectorKeepsDiskWithUnknownAgeAtMediumConfidence()
    {
        var detector = CreateDiskDetector(Row("""{"id":"d2","name":"disk-2","skuName":"Standard_LRS","sizeGb":64}"""));

        var finding = (await detector.DetectAsync(Context, CancellationToken.None)).Should().ContainSingle().Subject;

        finding.AgeDays.Should().BeNull();
        finding.Confidence.Should().Be(FindingConfidence.Medium);
    }

    [Fact]
    public async Task StoppedVmDetectorUsesVmSizeAsSkuAndVmResourceType()
    {
        var argClient = Substitute.For<IArgClient>();
        argClient.QueryAsync(Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<JsonElement>>([Row("""{"id":"vm-1","name":"vm-1","vmSize":"Standard_D2s_v5"}""")]));

        var finding = (await new StoppedNotDeallocatedVmDetector(argClient).DetectAsync(Context, CancellationToken.None))
            .Should().ContainSingle().Subject;

        finding.ResourceType.Should().Be("microsoft.compute/virtualmachines");
        finding.SkuOrSize.Should().Be("Standard_D2s_v5");
    }

    [Fact]
    public async Task OrphanedPublicIpDetectorReportsUnattachedAddressWithHighConfidence()
    {
        var argClient = Substitute.For<IArgClient>();
        argClient.QueryAsync(Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<JsonElement>>([Row("""{"id":"pip-1","name":"pip-1","skuName":"Standard"}""")]));

        var finding = (await new OrphanedPublicIpDetector(argClient).DetectAsync(Context, CancellationToken.None))
            .Should().ContainSingle().Subject;

        finding.ResourceType.Should().Be("microsoft.network/publicipaddresses");
        finding.SkuOrSize.Should().Be("Standard");
        finding.Confidence.Should().Be(FindingConfidence.High);
    }

    [Fact]
    public async Task OrphanedNicDetectorReportsUnattachedInterfaceWithHighConfidence()
    {
        var argClient = Substitute.For<IArgClient>();
        argClient.QueryAsync(Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<JsonElement>>([Row("""{"id":"nic-1","name":"nic-1"}""")]));

        var finding = (await new OrphanedNicDetector(argClient).DetectAsync(Context, CancellationToken.None))
            .Should().ContainSingle().Subject;

        finding.ResourceType.Should().Be("microsoft.network/networkinterfaces");
        finding.Confidence.Should().Be(FindingConfidence.High);
    }

    [Theory]
    [InlineData(KqlQueries.OrphanedDisks)]
    [InlineData(KqlQueries.OrphanedPublicIps)]
    [InlineData(KqlQueries.OrphanedNics)]
    [InlineData(KqlQueries.StoppedNotDeallocatedVms)]
    [InlineData(KqlQueries.RunningVms)]
    public void EmbeddedQueriesLoadAndHonourExemptTag(string fileName)
    {
        var kql = KqlQueries.Load(fileName);

        kql.Should().Contain("finops-exempt");
        kql.Should().Contain("project");
    }

    private static OrphanedDiskDetector CreateDiskDetector(JsonElement row)
    {
        var argClient = Substitute.For<IArgClient>();
        argClient.QueryAsync(Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<JsonElement>>([row]));

        return new OrphanedDiskDetector(argClient, Microsoft.Extensions.Options.Options.Create(new ScanOptions()));
    }

    private static JsonElement Row(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
