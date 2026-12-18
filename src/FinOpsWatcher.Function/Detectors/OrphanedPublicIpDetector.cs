using System.Text.Json;
using FinOpsWatcher.Function.Abstractions;
using FinOpsWatcher.Function.Models;
using FinOpsWatcher.Function.Queries;

namespace FinOpsWatcher.Function.Detectors;

/// <summary>Public IP addresses not attached to a NIC, load balancer, or NAT gateway.</summary>
public sealed class OrphanedPublicIpDetector(IArgClient argClient)
    : ArgWasteDetector(argClient, KqlQueries.OrphanedPublicIps)
{
    public override string Name => "orphaned-public-ips";

    protected override WasteFinding? Map(JsonElement row) =>
        CreateFinding(
            row,
            WasteCategory.OrphanedPublicIp,
            "microsoft.network/publicipaddresses",
            row.Text("skuName"),
            ageDays: null,
            sizeGb: null,
            FindingConfidence.High,
            "Public IP address is not associated with any resource.",
            "Delete the public IP address if it is no longer needed.");
}
