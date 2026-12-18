---
mode: 'agent'
description: 'Step 3 — Azure Resource Graph detectors for orphaned disks, public IPs, NICs, stopped-not-deallocated VMs.'
---
Load skill `.github/skills/arg-orphan-queries/SKILL.md` and implement:
- `ArgClient` wrapper: runs a KQL query across subscriptions using ARG `resources` API with `$skipToken` paging, `top` 1000, retry on 429/503, and returns `IReadOnlyList<JsonElement>`/typed rows. Batch subscriptions in groups of 1000 (ARG limit).
- Embedded resources in `Queries/`: `orphaned-disks.kql`, `orphaned-public-ips.kql`, `orphaned-nics.kql`, `stopped-not-deallocated-vms.kql`, `running-vms.kql` (used by step 04).
- Detectors: `OrphanedDiskDetector`, `OrphanedPublicIpDetector`, `OrphanedNicDetector`, `StoppedNotDeallocatedVmDetector`. Apply `OrphanedDiskMinAgeDays` (use `timeCreated`; fall back to 0 if absent → mark Confidence=Medium).
- Each finding includes a human-readable `Reason` and `Recommendation` (e.g., "Snapshot then delete", "Deallocate VM").
Validate: unit tests with a fake `IArgClient` returning canned rows; test KQL files load and contain required `project` columns.
