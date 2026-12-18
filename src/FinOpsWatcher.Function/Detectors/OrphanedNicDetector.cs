using System.Text.Json;
using FinOpsWatcher.Function.Abstractions;
using FinOpsWatcher.Function.Models;
using FinOpsWatcher.Function.Queries;

namespace FinOpsWatcher.Function.Detectors;

/// <summary>Network interfaces not attached to a virtual machine or private endpoint.</summary>
public sealed class OrphanedNicDetector(IArgClient argClient)
    : ArgWasteDetector(argClient, KqlQueries.OrphanedNics)
{
    public override string Name => "orphaned-nics";

    protected override WasteFinding? Map(JsonElement row) =>
        CreateFinding(
            row,
            WasteCategory.OrphanedNic,
            "microsoft.network/networkinterfaces",
            skuOrSize: null,
            ageDays: null,
            sizeGb: null,
            FindingConfidence.High,
            "Network interface is not attached to a virtual machine or private endpoint.",
            "Delete the network interface if it is no longer needed.");
}
