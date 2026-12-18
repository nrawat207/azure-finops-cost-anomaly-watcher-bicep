# Detectors

Each detector implements `IWasteDetector` and returns `WasteFinding` records. ARG-based detectors run the KQL file under `src/FinOpsWatcher.Function/Queries/` through `ArgClient`, which pages results with `$skipToken`. Resources tagged `finops-exempt` (any value) are removed by the orchestrator, and the KQL files also filter them out.

| Detector | Category | Query file | Default rule |
|---|---|---|---|
| Orphaned disk | Storage | [orphaned-disks.kql](../src/FinOpsWatcher.Function/Queries/orphaned-disks.kql) | Unattached and older than `OrphanedDiskMinAgeDays` (7) |
| Orphaned public IP | Network | [orphaned-public-ips.kql](../src/FinOpsWatcher.Function/Queries/orphaned-public-ips.kql) | Not attached to an IP configuration or NAT gateway |
| Orphaned NIC | Network | [orphaned-nics.kql](../src/FinOpsWatcher.Function/Queries/orphaned-nics.kql) | Not attached to a VM and not used by a private endpoint |
| Stopped, not deallocated VM | Compute | [stopped-not-deallocated-vms.kql](../src/FinOpsWatcher.Function/Queries/stopped-not-deallocated-vms.kql) | Power state `PowerState/stopped`, so compute is still billed |
| Idle VM | Compute | [running-vms.kql](../src/FinOpsWatcher.Function/Queries/running-vms.kql) plus Azure Monitor | Metrics below thresholds (see below) |

## Orphaned disk

- **Filter:** `managedBy` is empty, `diskState` is `Unattached`, and the name is not an Azure Site Recovery replica (`-ASRReplica`, `ms-asr-`, `asrseeddisk-`).
- **Threshold:** `Scan:OrphanedDiskMinAgeDays` (default 7). Younger disks are ignored to avoid flagging disks in a deployment in progress.
- **False positives:** disks that are kept on purpose as backups or detached data disks awaiting a migration. Tag them `finops-exempt`.

## Orphaned public IP

- **Filter:** no `ipConfiguration` and no `natGateway`.
- **False positives:** reserved static IPs held for DNS cutovers or a planned deployment. Tag them `finops-exempt`.
- **Cost:** the Standard static IPv4 hourly rate times 730 hours. Basic SKU IPs have no price in the lookup and use the fallback table.

## Orphaned NIC

- **Filter:** no `virtualMachine` and no `privateEndpoint`.
- **Cost:** NICs have no direct charge, so the estimate is 0 and `CostSource` is `None`. The NIC is still reported because it is clutter and often blocks deletion of its network.

## Stopped, not deallocated VM

- **Filter:** power state `PowerState/stopped`. A VM that is stopped with a standard status still reserves compute, and it is billed.
- **Action:** deallocate the VM. Deallocation frees compute but still bills disks and public IPs.

## Idle VM

The idle detector runs only on running VMs. It reads three metrics for `Scan:IdleVm:LookbackDays` (default 7) at hourly granularity from Azure Monitor:

| Metric | Use |
|---|---|
| `Percentage CPU` (average and maximum) | CPU usage |
| `Network In Total` and `Network Out Total` (summed per hour) | Network throughput |

A VM is idle when all three conditions hold:

| Setting | Default | Meaning |
|---|---|---|
| `Scan:IdleVm:AvgCpuPercentThreshold` | 5 | Average CPU must be below this value |
| `Scan:IdleVm:MaxCpuPercentThreshold` | 15 | Maximum CPU must be below this value |
| `Scan:IdleVm:NetworkBytesPerSecThreshold` | 1000 | Average network bytes per second must be below this value |

**Confidence** comes from coverage, which is the number of CPU points received divided by `LookbackDays * 24`:

| Coverage | Confidence |
|---|---|
| 95% or more | High |
| 80% to 95% | Medium |
| Below 80% | Low (kept for the report, not alerted) |

A VM with no CPU data is not reported. Network data alone never makes a VM idle.

**Tuning:**
- Lower `AvgCpuPercentThreshold` and `NetworkBytesPerSecThreshold` to reduce noise. Raise them to surface more VMs.
- Set `SkipProdTagged` to true to exclude VMs tagged `environment=prod`.
- Batch-processing VMs that are idle most of the time will be flagged. Use `finops-exempt` for these.

See [ADR 0007](./adr/0007-idle-vm-detection.md) for the reasoning.

## Enabling and disabling detectors

`Scan:EnabledDetectors` is a list of detector names. An empty list runs all detectors. Names are compared case-insensitively. A disabled detector is not invoked.
