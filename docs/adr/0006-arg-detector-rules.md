# ADR 0006: Resource Graph queries and orphan detector rules

## Status
Accepted

## Context
Step 03 adds four detectors that run Azure Resource Graph (ARG) queries: orphaned disks, orphaned public IPs, orphaned NICs, and stopped-not-deallocated VMs. The rules need a decision where the source material is silent or ambiguous.

## Decision
- ARG is called with the `Azure.ResourceManager.ResourceGraph` SDK (`GetResourcesAsync` on the tenant resource), as named in the tech stack. The SDK handles paging through `SkipToken`. `ArgClient` batches subscriptions in groups of 1000, the ARG per-request limit.
- The KQL lives in `Queries/*.kql` as embedded resources. Each query excludes resources tagged `finops-exempt` and projects only the columns the detectors read.
- A disk with no `timeCreated` returns no `ageDays`. The age gate is skipped and the finding is kept at Medium confidence. The spec's "fall back to 0" would have hidden these disks, which is a worse failure than a Medium-confidence report.
- Disks younger than `ScanOptions.OrphanedDiskMinAgeDays` (default 7) are excluded. Other disks are High confidence.
- Public IPs, NICs, and stopped-not-deallocated VMs are High confidence. Each ARG query already excludes resources attached to something: disks by `managedBy`, public IPs by `ipConfiguration` and `natGateway`, and NICs by `virtualMachine` and `privateEndpoint`.
- `WasteFinding.SizeGb` is an optional trailing parameter. The cost estimator (step 05) uses it for disk pricing.
- Detectors report waste only. Estimated cost is 0 until the estimator runs. Nothing is deleted automatically, because ARG is eventually consistent and the recommendation is for a human to act.

## Consequences
- Adding a detector is one class that extends `ArgWasteDetector` plus one DI line, plus a KQL file.
- The SDK call path is exercised by detector tests only through `IArgClient`. Paging and batching in `ArgClient` have no unit test yet. Those need a mock `ArmClient` transport.
