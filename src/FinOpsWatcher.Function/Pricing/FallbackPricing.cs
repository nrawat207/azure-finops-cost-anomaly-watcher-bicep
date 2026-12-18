using System.Reflection;
using System.Text.Json;
using FinOpsWatcher.Function.Models;

namespace FinOpsWatcher.Function.Pricing;

/// <summary>Bundled approximate prices, used when the Retail Prices API cannot price a finding.</summary>
public static class FallbackPricing
{
    public const decimal HoursPerMonth = 730m;

    private static readonly Lazy<Table> LazyTable = new(Load);

    /// <summary>Monthly USD estimate from the fallback table, or null when the table has no entry.</summary>
    public static decimal? Estimate(WasteFinding finding)
    {
        var table = LazyTable.Value;
        switch (finding.Category)
        {
            case WasteCategory.OrphanedDisk:
                return finding.SkuOrSize is not null
                       && finding.SizeGb is { } sizeGb
                       && table.DiskMonthlyUsdPerGb.TryGetValue(finding.SkuOrSize, out var perGb)
                    ? perGb * sizeGb
                    : null;
            case WasteCategory.OrphanedPublicIp:
                return table.PublicIpStaticMonthlyUsd;
            case WasteCategory.StoppedNotDeallocatedVm:
            case WasteCategory.IdleVm:
                return finding.SkuOrSize is not null && table.VmHourlyUsd.TryGetValue(finding.SkuOrSize, out var hourly)
                    ? hourly * HoursPerMonth
                    : null;
            default:
                return null;
        }
    }

    private static Table Load()
    {
        using var stream = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream("FinOpsWatcher.Function.Pricing.pricing-fallback.json")
            ?? throw new InvalidOperationException("Embedded pricing-fallback.json was not found.");

        var raw = JsonSerializer.Deserialize<RawTable>(stream, JsonOptions)
            ?? throw new InvalidOperationException("pricing-fallback.json is empty.");

        return new Table(
            CaseInsensitive(raw.VmHourlyUsd),
            CaseInsensitive(raw.DiskMonthlyUsdPerGb),
            raw.PublicIpStaticMonthlyUsd);
    }

    private static Dictionary<string, decimal> CaseInsensitive(Dictionary<string, decimal>? source) =>
        new(source ?? [], StringComparer.OrdinalIgnoreCase);

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private sealed record RawTable(
        Dictionary<string, decimal>? VmHourlyUsd,
        Dictionary<string, decimal>? DiskMonthlyUsdPerGb,
        decimal PublicIpStaticMonthlyUsd);

    private sealed record Table(
        Dictionary<string, decimal> VmHourlyUsd,
        Dictionary<string, decimal> DiskMonthlyUsdPerGb,
        decimal PublicIpStaticMonthlyUsd);
}
