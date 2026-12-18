using System.Text.Json;
using Azure.ResourceManager;
using Azure.ResourceManager.ResourceGraph;
using Azure.ResourceManager.ResourceGraph.Models;
using FinOpsWatcher.Function.Abstractions;

namespace FinOpsWatcher.Function.Services;

/// <summary>
/// Runs Resource Graph queries through the Azure SDK, so authentication and the built-in
/// 429/503 retry policy are shared with the rest of the SDK usage.
/// </summary>
public sealed class ArgClient(ArmClient armClient) : IArgClient
{
    /// <summary>Resource Graph accepts at most 1000 subscriptions per request.</summary>
    internal const int MaxSubscriptionsPerRequest = 1000;

    internal const int PageSize = 1000;

    public async Task<IReadOnlyList<JsonElement>> QueryAsync(string kql, IReadOnlyList<string> subscriptionIds, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(kql);
        ArgumentNullException.ThrowIfNull(subscriptionIds);

        Azure.ResourceManager.Resources.TenantResource? tenant = null;
        await foreach (var candidate in armClient.GetTenants().GetAllAsync(cancellationToken))
        {
            tenant = candidate;
            break;
        }

        if (tenant is null)
        {
            throw new InvalidOperationException("No tenant is visible to the Function identity.");
        }

        var rows = new List<JsonElement>();
        if (subscriptionIds.Count == 0)
        {
            await QueryAllPagesAsync(tenant, kql, [], rows, cancellationToken);
            return rows;
        }

        for (var offset = 0; offset < subscriptionIds.Count; offset += MaxSubscriptionsPerRequest)
        {
            var batch = subscriptionIds.Skip(offset).Take(MaxSubscriptionsPerRequest).ToList();
            await QueryAllPagesAsync(tenant, kql, batch, rows, cancellationToken);
        }

        return rows;
    }

    private static async Task QueryAllPagesAsync(
        Azure.ResourceManager.Resources.TenantResource tenant,
        string kql,
        IReadOnlyList<string> subscriptions,
        List<JsonElement> rows,
        CancellationToken cancellationToken)
    {
        string? skipToken = null;
        do
        {
            var content = new ResourceQueryContent(kql)
            {
                Options = new ResourceQueryRequestOptions
                {
                    Top = PageSize,
                    ResultFormat = ResultFormat.ObjectArray,
                    SkipToken = skipToken,
                },
            };
            foreach (var subscription in subscriptions)
            {
                content.Subscriptions.Add(subscription);
            }

            var response = await tenant.GetResourcesAsync(content, cancellationToken);
            var result = response.Value;

            using var document = JsonDocument.Parse(result.Data.ToMemory());
            if (document.RootElement.ValueKind == JsonValueKind.Array)
            {
                // Clone so each row outlives the JsonDocument that owns it.
                rows.AddRange(document.RootElement.EnumerateArray().Select(row => row.Clone()));
            }

            skipToken = result.SkipToken;
        }
        while (!string.IsNullOrEmpty(skipToken));
    }
}
