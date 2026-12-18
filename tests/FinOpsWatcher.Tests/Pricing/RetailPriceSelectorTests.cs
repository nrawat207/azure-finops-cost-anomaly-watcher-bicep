using FinOpsWatcher.Function.Pricing;
using FluentAssertions;
using Xunit;

namespace FinOpsWatcher.Tests.Pricing;

public sealed class RetailPriceSelectorTests
{
    [Theory]
    [InlineData(100, "P10")]
    [InlineData(128, "P10")]
    [InlineData(129, "P15")]
    public void DiskTierRoundsUpToSmallestFittingPremiumTier(int sizeGb, string expectedTier)
    {
        RetailPriceSelector.DiskTier("Premium_LRS", sizeGb).Should().Be(expectedTier);
    }

    [Theory]
    [InlineData("StandardSSD_LRS", 128, "E10")]
    [InlineData("Standard_LRS", 128, "S10")]
    public void DiskTierUsesFamilyPrefix(string sku, int sizeGb, string expectedTier)
    {
        RetailPriceSelector.DiskTier(sku, sizeGb).Should().Be(expectedTier);
    }

    [Fact]
    public void DiskTierIsNullForSkusThatAreNotPricedHere()
    {
        RetailPriceSelector.DiskTier("Premium_ZRS", 128).Should().BeNull();
        RetailPriceSelector.DiskProduct("UltraSSD_LRS").Should().BeNull();
    }

    [Fact]
    public void DiskMonthlyIgnoresDiskMountMeters()
    {
        var items = new[]
        {
            Item(meter: "P10 Disk Mount", unitPrice: 0.01m),
            Item(meter: "P10 LRS Disk", unitPrice: 19.71m)
        };

        RetailPriceSelector.DiskMonthly(items, "P10").Should().Be(19.71m);
    }

    [Fact]
    public void VmMonthlyExcludesWindowsAndSpotAndUsesCheapestLinuxRate()
    {
        var items = new[]
        {
            Item(arm: "Standard_D2s_v5", product: "Virtual Machines Dsv5 Series Windows", unit: "1 Hour", unitPrice: 0.01m),
            Item(arm: "Standard_D2s_v5", product: "Virtual Machines Dsv5 Series", meter: "D2s v5 Spot", unit: "1 Hour", unitPrice: 0.002m),
            Item(arm: "Standard_D2s_v5", product: "Virtual Machines Dsv5 Series", meter: "D2s v5", unit: "1 Hour", unitPrice: 0.096m),
            Item(arm: "Standard_D2s_v5", product: "Virtual Machines Dsv5 Series", meter: "D2s v5 Alt", unit: "1 Hour", unitPrice: 0.12m)
        };

        RetailPriceSelector.VmMonthly(items, "Standard_D2s_v5").Should().Be(0.096m * 730m);
    }

    [Fact]
    public void PublicIpMonthlyConvertsHourlyRateToMonth()
    {
        var items = new[] { Item(unit: "1 Hour", unitPrice: 0.005m) };

        RetailPriceSelector.PublicIpMonthly(items).Should().Be(3.65m);
    }

    private static RetailPriceItem Item(
        string? arm = null,
        string? product = null,
        string? meter = null,
        string? unit = null,
        decimal unitPrice = 0m) =>
        new(arm, product, null, meter, unit, unitPrice, "Consumption");
}
