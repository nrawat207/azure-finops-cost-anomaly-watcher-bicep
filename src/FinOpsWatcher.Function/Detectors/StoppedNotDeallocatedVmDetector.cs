using System.Text.Json;
using FinOpsWatcher.Function.Abstractions;
using FinOpsWatcher.Function.Models;
using FinOpsWatcher.Function.Queries;

namespace FinOpsWatcher.Function.Detectors;

/// <summary>VMs stopped from inside the guest OS. They keep their compute meter running until deallocated.</summary>
public sealed class StoppedNotDeallocatedVmDetector(IArgClient argClient)
    : ArgWasteDetector(argClient, KqlQueries.StoppedNotDeallocatedVms)
{
    public override string Name => "stopped-not-deallocated-vms";

    protected override WasteFinding? Map(JsonElement row) =>
        CreateFinding(
            row,
            WasteCategory.StoppedNotDeallocatedVm,
            "microsoft.compute/virtualmachines",
            row.Text("vmSize"),
            ageDays: null,
            sizeGb: null,
            FindingConfidence.High,
            "VM is stopped but not deallocated, so its compute is still billed.",
            "Deallocate the VM (az vm deallocate) if it is not needed.");
}
