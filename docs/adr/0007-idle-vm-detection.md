# ADR 0007: Idle VM detection from Azure Monitor metrics

## Status
Accepted

## Context
Step 04 adds an idle-VM detector. It must read CPU and network metrics per running VM and classify each VM as idle or not, with a confidence level. The inputs and thresholds come from the idle-vm-detection skill.

## Decision
- The metrics client is `Azure.Monitor.Query` 1.7.1 (`MetricsQueryClient.QueryResourceAsync`), which is the per-resource API. The `Azure.Monitor.Query.Metrics` 1.0.0 package was rejected because its `MetricsClient` is a regional batch API that does not fit a per-VM query.
- Metrics are "Percentage CPU", "Network In Total", and "Network Out Total" at 1-hour granularity over `LookbackDays` (default 7).
- Average network bytes per second is `sum(hourly totals) / (hour count * 3600)`. The 1,000 B/s threshold is applied to this value.
- A VM is idle only when average CPU < 5%, maximum CPU < 15%, and average network < 1,000 B/s. Thresholds are in `IdleVmOptions`.
- Coverage is CPU data points divided by `LookbackDays * 24`, capped at 1. Confidence is High at coverage >= 0.95, Medium at >= 0.80, and Low otherwise.
- Low-confidence findings are reported but must never trigger an alert. The step 05 publisher enforces this.
- A VM with no CPU data gets no verdict. Per-VM `RequestFailedException` is logged and skipped, so one VM cannot fail the scan.
- `MaxConcurrency` (default 8, range 1 to 64) bounds parallel metric queries. `SkipProdTagged` (default false) excludes VMs tagged `environment=Prod`.
- Estimated cost stays 0 until the cost estimator runs in step 05.

## Deviations from the spec
- The "VMs younger than lookback" exclusion is not implemented. `running-vms.kql` does not project `timeCreated`. Low coverage already covers young VMs, because they have fewer data points.
- Disk read/write metrics are not queried. The idle criteria use CPU and network only.

## Consequences
- The classifier (`IdleVmClassifier`) is pure and unit-tested. The detector is tested through `IVmMetricsClient` fakes.
- The Azure Monitor query path is not exercised against live Azure. Metric aggregation shapes come from the SDK types that compiled.
