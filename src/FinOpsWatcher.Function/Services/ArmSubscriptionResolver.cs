using Azure.ResourceManager;
using Azure.ResourceManager.Resources.Models;
using FinOpsWatcher.Function.Abstractions;
using FinOpsWatcher.Function.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FinOpsWatcher.Function.Services;

/// <summary>Uses configured subscription ids, or every enabled subscription the identity can read.</summary>
public sealed class ArmSubscriptionResolver(
    ArmClient armClient,
    IOptions<ScanOptions> scanOptions,
    ILogger<ArmSubscriptionResolver> logger) : ISubscriptionResolver
{
    public async Task<IReadOnlyList<string>> ResolveAsync(CancellationToken cancellationToken)
    {
        var configured = scanOptions.Value.SubscriptionIds;
        if (configured.Count > 0)
        {
            return configured.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        var ids = new List<string>();
        await foreach (var subscription in armClient.GetSubscriptions().GetAllAsync(cancellationToken))
        {
            if (subscription.Data.State == SubscriptionState.Enabled)
            {
                ids.Add(subscription.Data.SubscriptionId);
            }
        }

        logger.LogInformation("Resolved {SubscriptionCount} enabled subscriptions", ids.Count);
        return ids;
    }
}
