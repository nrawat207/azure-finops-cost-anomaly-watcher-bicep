using FinOpsWatcher.Function.Models;
using FinOpsWatcher.Function.Pricing;
using FluentAssertions;
using Xunit;

namespace FinOpsWatcher.Tests.Pricing;

public sealed class FallbackPricingTests
{
    [Fact]
    public void DiskEstimateIsPerGbRateTimesSize()
    {
        var finding = Finding(WasteCategory.OrphanedDisk, sku: "Premium_LRS", sizeGb: 100);

        FallbackPricing.Estimate(finding).Should().Be(15m);
    }

    [Fact]
    public void NetworkInterfaceHasNoFallbackPrice()
    {
        FallbackPricing.Estimate(Finding(WasteCategory.OrphanedNic)).Should().BeNull();
    }

    [Fact]
    public void UnknownVmSizeHasNoFallbackPrice()
    {
        FallbackPricing.Estimate(Finding(WasteCategory.IdleVm, sku: "Standard_Unknown_v9")).Should().BeNull();
    }

    private static WasteFinding Finding(WasteCategory category, string? sku = null, int? sizeGb = null) =>
        new(
            Id: "/subscriptions/s/resourceGroups/rg/providers/x/y",
            Name: "res",
            ResourceType: "type",
            Category: category,
            SubscriptionId: "s",
            ResourceGroup: "rg",
            Location: "eastus",
            SkuOrSize: sku,
            AgeDays: null,
            EstimatedMonthlyCostUsd: 0m,
            Confidence: FindingConfidence.High,
            Reason: "reason",
            Tags: new Dictionary<string, string>(),
            Recommendation: "rec",
            SizeGb: sizeGb);
}
