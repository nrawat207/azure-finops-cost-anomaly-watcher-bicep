using System.Text.Json.Serialization;
using FinOpsWatcher.Function.Models;

namespace FinOpsWatcher.Function.Pricing;

/// <summary>One row from the Azure Retail Prices API (only the fields used for selection).</summary>
public sealed record RetailPriceItem(
    [property: JsonPropertyName("armSkuName")] string? ArmSkuName,
    [property: JsonPropertyName("productName")] string? ProductName,
    [property: JsonPropertyName("skuName")] string? SkuName,
    [property: JsonPropertyName("meterName")] string? MeterName,
    [property: JsonPropertyName("unitOfMeasure")] string? UnitOfMeasure,
    [property: JsonPropertyName("unitPrice")] decimal UnitPrice,
    [property: JsonPropertyName("type")] string? Type);

/// <summary>Pure selection rules that turn Retail Prices rows into monthly USD estimates.</summary>
public static class RetailPriceSelector
{
    private static readonly (string Tier, int SizeGb)[] DiskTiers =
    [
        ("P1", 4), ("P2", 8), ("P3", 16), ("P4", 32), ("P6", 64), ("P10", 128), ("P15", 256), ("P20", 512),
        ("P30", 1024), ("P40", 2048), ("P50", 4096), ("P60", 8192), ("P70", 16384), ("P80", 32767)
    ];

    private static readonly Dictionary<string, (string Product, string Prefix)> DiskFamilies =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Premium_LRS"] = ("Premium SSD Managed Disks", "P"),
            ["StandardSSD_LRS"] = ("Standard SSD Managed Disks", "E"),
            ["Standard_LRS"] = ("Standard HDD Managed Disks", "S")
        };

    /// <summary>Retail product name for an ARG disk SKU, or null when the SKU is not priced here (for example ZRS or Ultra).</summary>
    public static string? DiskProduct(string? armDiskSku) =>
        armDiskSku is not null && DiskFamilies.TryGetValue(armDiskSku, out var family) ? family.Product : null;

    /// <summary>Smallest disk tier whose size is at least <paramref name="sizeGb"/>, or null when none fits.</summary>
    public static string? DiskTier(string? armDiskSku, int sizeGb)
    {
        if (armDiskSku is null || !DiskFamilies.TryGetValue(armDiskSku, out var family))
        {
            return null;
        }

        foreach (var (tier, size) in DiskTiers)
        {
            if (size >= sizeGb)
            {
                return family.Prefix + tier[1..];
            }
        }

        return null;
    }

    /// <summary>Monthly storage charge for a disk tier. The "Disk Mount" meters are not the storage charge and are ignored.</summary>
    public static decimal? DiskMonthly(IEnumerable<RetailPriceItem> items, string tierName)
    {
        var meter = $"{tierName} LRS Disk";
        var price = items.FirstOrDefault(i =>
            string.Equals(i.MeterName, meter, StringComparison.OrdinalIgnoreCase)
            && i.UnitPrice > 0);
        return price?.UnitPrice;
    }

    /// <summary>Monthly price of a static Standard public IPv4 address (hourly rate × 730).</summary>
    public static decimal? PublicIpMonthly(IEnumerable<RetailPriceItem> items)
    {
        var hourly = items
            .Where(i => string.Equals(i.UnitOfMeasure, "1 Hour", StringComparison.OrdinalIgnoreCase)
                        && i.UnitPrice > 0)
            .Select(i => i.UnitPrice)
            .Cast<decimal?>()
            .FirstOrDefault();
        return hourly is { } h ? h * FallbackPricing.HoursPerMonth : null;
    }

    /// <summary>
    /// Monthly on-demand Linux price for a VM size (hourly × 730). Spot, low-priority and Windows
    /// meters are excluded because the finding does not carry the OS.
    /// </summary>
    public static decimal? VmMonthly(IEnumerable<RetailPriceItem> items, string armSkuName)
    {
        var hourly = items
            .Where(i => string.Equals(i.ArmSkuName, armSkuName, StringComparison.OrdinalIgnoreCase)
                        && string.Equals(i.UnitOfMeasure, "1 Hour", StringComparison.OrdinalIgnoreCase)
                        && i.UnitPrice > 0
                        && !ContainsAny(i.ProductName, "Spot", "Low Priority", "Windows")
                        && !ContainsAny(i.MeterName, "Spot", "Low Priority"))
            .Select(i => i.UnitPrice)
            .Cast<decimal?>()
            .Min();
        return hourly is { } h ? h * FallbackPricing.HoursPerMonth : null;
    }

    private static bool ContainsAny(string? value, params string[] needles) =>
        value is not null && needles.Any(n => value.Contains(n, StringComparison.OrdinalIgnoreCase));
}
