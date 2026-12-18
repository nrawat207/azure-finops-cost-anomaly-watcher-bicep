using System.Net.Http.Json;
using FinOpsWatcher.Function.Abstractions;
using FinOpsWatcher.Function.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace FinOpsWatcher.Function.Pricing;

/// <summary>
/// Prices findings from the public Azure Retail Prices API. Results are cached per query for 24 hours.
/// When a finding cannot be priced (API failure or no match) the bundled fallback table is used.
/// </summary>
public sealed class RetailPriceCostEstimator(
    HttpClient httpClient,
    IMemoryCache cache,
    ILogger<RetailPriceCostEstimator> logger) : ICostEstimator
{
    public const string BaseAddress = "https://prices.azure.com/";
    public const string ApiVersion = "2023-01-01-preview";
    public static readonly TimeSpan CacheDuration = TimeSpan.FromHours(24);

    private const int MaxPages = 20;

    public async Task<IReadOnlyList<WasteFinding>> EstimateAsync(
        IReadOnlyList<WasteFinding> findings,
        CancellationToken cancellationToken)
    {
        var priced = new List<WasteFinding>(findings.Count);
        foreach (var finding in findings)
        {
            priced.Add(await PriceAsync(finding, cancellationToken).ConfigureAwait(false));
        }

        return priced;
    }

    private async Task<WasteFinding> PriceAsync(WasteFinding finding, CancellationToken ct)
    {
        if (finding.Category == WasteCategory.OrphanedNic)
        {
            return Priced(finding, 0m, CostSources.None);
        }

        var query = BuildQuery(finding);
        if (query is not null)
        {
            try
            {
                var items = await GetItemsAsync(query.Value.Filter, ct).ConfigureAwait(false);
                var monthly = query.Value.Select(items);
                if (monthly is { } amount)
                {
                    return Priced(finding, Round(amount), CostSources.RetailApi);
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
            {
                if (ct.IsCancellationRequested)
                {
                    throw;
                }

                logger.LogWarning("Retail Prices lookup failed for finding {FindingId}; using fallback. Error type {ErrorType}.",
                    finding.Id, ex.GetType().Name);
            }
        }

        var fallback = FallbackPricing.Estimate(finding);
        return fallback is { } fb
            ? Priced(finding, Round(fb), CostSources.Fallback)
            : Priced(finding, 0m, CostSources.None);
    }

    /// <summary>Builds the OData filter and the selector for a finding, or null when the finding has no retail meter.</summary>
    internal static (string Filter, Func<IEnumerable<RetailPriceItem>, decimal?> Select)? BuildQuery(WasteFinding finding)
    {
        switch (finding.Category)
        {
            case WasteCategory.OrphanedDisk:
            {
                var product = RetailPriceSelector.DiskProduct(finding.SkuOrSize);
                if (product is null || finding.SizeGb is not { } sizeGb)
                {
                    return null;
                }

                var tier = RetailPriceSelector.DiskTier(finding.SkuOrSize, sizeGb);
                if (tier is null)
                {
                    return null;
                }

                var filter = $"serviceName eq 'Storage' and productName eq '{Escape(product)}' and meterName eq '{Escape(tier + " LRS Disk")}'";
                return (filter, items => RetailPriceSelector.DiskMonthly(items, tier));
            }
            case WasteCategory.OrphanedPublicIp:
            {
                const string filter = "serviceName eq 'Virtual Network' and productName eq 'IP Addresses' and skuName eq 'Standard' and meterName eq 'Standard IPv4 Static Public IP'";
                return (filter, RetailPriceSelector.PublicIpMonthly);
            }
            case WasteCategory.StoppedNotDeallocatedVm:
            case WasteCategory.IdleVm:
            {
                if (string.IsNullOrWhiteSpace(finding.SkuOrSize) || string.IsNullOrWhiteSpace(finding.Location))
                {
                    return null;
                }

                var size = finding.SkuOrSize;
                var filter = $"serviceName eq 'Virtual Machines' and armRegionName eq '{Escape(finding.Location.ToLowerInvariant())}' and armSkuName eq '{Escape(size)}' and priceType eq 'Consumption'";
                return (filter, items => RetailPriceSelector.VmMonthly(items, size));
            }
            default:
                return null;
        }
    }

    private async Task<IReadOnlyList<RetailPriceItem>> GetItemsAsync(string filter, CancellationToken ct)
    {
        var cacheKey = "retail:" + filter;
        if (cache.TryGetValue(cacheKey, out IReadOnlyList<RetailPriceItem>? cached) && cached is not null)
        {
            return cached;
        }

        var items = await FetchAllPagesAsync(filter, ct).ConfigureAwait(false);
        cache.Set(cacheKey, items, CacheDuration);
        return items;
    }

    private async Task<IReadOnlyList<RetailPriceItem>> FetchAllPagesAsync(string filter, CancellationToken ct)
    {
        var all = new List<RetailPriceItem>();
        var next = $"api/retail/prices?api-version={ApiVersion}&$filter={Uri.EscapeDataString(filter)}";

        for (var page = 0; next is not null && page < MaxPages; page++)
        {
            var response = await httpClient.GetFromJsonAsync<RetailPriceResponse>(next, ct).ConfigureAwait(false);
            if (response?.Items is { } items)
            {
                all.AddRange(items);
            }

            next = FollowablePageLink(response?.NextPageLink);
        }

        return all;
    }

    /// <summary>Only follow pagination links that stay on the Retail Prices host.</summary>
    internal static string? FollowablePageLink(string? link)
    {
        if (string.IsNullOrWhiteSpace(link)
            || !Uri.TryCreate(link, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps
            || !string.Equals(uri.Host, "prices.azure.com", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return uri.PathAndQuery.TrimStart('/');
    }

    private static WasteFinding Priced(WasteFinding finding, decimal cost, string source) =>
        finding with { EstimatedMonthlyCostUsd = cost, CostSource = source };

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string Escape(string value) => value.Replace("'", "''", StringComparison.Ordinal);

    private sealed record RetailPriceResponse(
        IReadOnlyList<RetailPriceItem>? Items,
        string? NextPageLink);
}
