using System.Text.Json;
using FinOpsWatcher.Function.Abstractions;
using FinOpsWatcher.Function.Models;
using FinOpsWatcher.Function.Options;
using FinOpsWatcher.Function.Queries;
using Microsoft.Extensions.Options;

namespace FinOpsWatcher.Function.Detectors;

/// <summary>Unattached managed disks older than <see cref="ScanOptions.OrphanedDiskMinAgeDays"/>.</summary>
public sealed class OrphanedDiskDetector(IArgClient argClient, IOptions<ScanOptions> options)
    : ArgWasteDetector(argClient, KqlQueries.OrphanedDisks)
{
    public override string Name => "orphaned-disks";

    protected override WasteFinding? Map(JsonElement row)
    {
        var ageDays = row.Int32("ageDays");

        // ARG returns no ageDays when timeCreated is missing. Keep the disk, but at Medium confidence (ADR 0006).
        if (ageDays is not null && ageDays < options.Value.OrphanedDiskMinAgeDays)
        {
            return null;
        }

        var sku = row.Text("skuName");
        var sizeGb = row.Int32("sizeGb");
        var reason = ageDays is null
            ? "Managed disk is unattached and its creation time is unknown."
            : $"Managed disk is unattached and was created {ageDays} days ago.";

        return CreateFinding(
            row,
            WasteCategory.OrphanedDisk,
            "microsoft.compute/disks",
            sku,
            ageDays,
            sizeGb,
            ageDays is null ? FindingConfidence.Medium : FindingConfidence.High,
            reason,
            "Snapshot the disk if its data may be needed, then delete the disk.");
    }
}
