using System.Text.Json;

namespace FinOpsWatcher.Function.Abstractions;

/// <summary>Runs a Kusto query against Azure Resource Graph and returns each row as a self-contained JSON object.</summary>
public interface IArgClient
{
    /// <param name="kql">The query text.</param>
    /// <param name="subscriptionIds">Subscriptions to query; empty means every subscription the identity can read.</param>
    Task<IReadOnlyList<JsonElement>> QueryAsync(string kql, IReadOnlyList<string> subscriptionIds, CancellationToken cancellationToken);
}
