using FinOpsWatcher.Function.Models;
using FinOpsWatcher.Function.Publishing;
using FluentAssertions;
using Xunit;

namespace FinOpsWatcher.Tests.Publishing;

public sealed class PublishingFormatTests
{
    [Fact]
    public void CsvNeutralisesFormulaPrefixesAndQuotesSpecialCharacters()
    {
        var finding = Finding(name: "=HYPERLINK(\"x\")", reason: "a, b \"quoted\"");
        var csv = FindingCsvFormatter.Format(Result(finding));

        var dataLine = csv.Split("\r\n")[1];
        dataLine.Should().Contain("\"'=HYPERLINK(\"\"x\"\")\"");
        dataLine.Should().Contain("\"a, b \"\"quoted\"\"\"");
    }

    [Fact]
    public void TeamsCardIsNullWhenNoFindingMeetsThreshold()
    {
        var lowConfidence = Finding(cost: 500m, confidence: FindingConfidence.Low);
        var cheap = Finding(cost: 1m, confidence: FindingConfidence.High);

        TeamsCardBuilder.Build(Result(lowConfidence, cheap), minMonthlyCostUsd: 5m, reportUrl: null)
            .Should().BeNull();
    }

    [Fact]
    public void TeamsCardIncludesOnlyEligibleFindingsAndReportLink()
    {
        var big = Finding(name: "big-disk", cost: 100m);
        var lowConfidence = Finding(name: "maybe-vm", cost: 300m, confidence: FindingConfidence.Low);

        var card = TeamsCardBuilder.Build(Result(big, lowConfidence), 5m, "https://example.test/report.json");

        card.Should().NotBeNull();
        var json = card!.ToJsonString();
        json.Should().Contain("big-disk");
        json.Should().NotContain("maybe-vm");
        json.Should().Contain("Action.OpenUrl");
        json.Should().Contain("https://example.test/report.json");
    }

    private static WasteFinding Finding(
        string name = "res",
        decimal cost = 10m,
        FindingConfidence confidence = FindingConfidence.High,
        string reason = "reason") =>
        new(
            Id: $"/subscriptions/s/{name}",
            Name: name,
            ResourceType: "Microsoft.Compute/disks",
            Category: WasteCategory.OrphanedDisk,
            SubscriptionId: "s",
            ResourceGroup: "rg",
            Location: "eastus",
            SkuOrSize: "Premium_LRS",
            AgeDays: 30,
            EstimatedMonthlyCostUsd: cost,
            Confidence: confidence,
            Reason: reason,
            Tags: new Dictionary<string, string>(),
            Recommendation: "delete",
            SizeGb: 128,
            CostSource: CostSources.Fallback);

    private static ScanResult Result(params WasteFinding[] findings) =>
        new("run-1", DateTimeOffset.UnixEpoch, TimeSpan.Zero, 1, findings, []);
}
