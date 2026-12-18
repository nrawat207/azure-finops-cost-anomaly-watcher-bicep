---
mode: 'agent'
description: 'Step 4 — Idle VM detection using ARG + Azure Monitor metrics.'
---
Load skill `.github/skills/idle-vm-detection/SKILL.md` and implement `IdleVmDetector`:
1. Get running VMs from `running-vms.kql`.
2. For each (batched, max concurrency configurable, default 8) query Azure Monitor metrics over `LookbackDays`: `Percentage CPU` (avg & max, PT1H grain), `Network In Total`, `Network Out Total`, `Disk Read Bytes`/`Disk Write Bytes`.
3. Classify **Idle** when avg CPU < threshold AND max CPU < max-threshold AND network B/s < threshold AND data coverage >= 80% of expected points. Otherwise skip. If coverage is low → Confidence=Low and do not alert.
4. Output `IdleVm` findings with `Recommendation` = "Rightsize / deallocate / schedule shutdown", include observed avg/max CPU in `Reason`.
5. Honor `finops-exempt` tag and tag `environment=prod` option (`SkipProdTagged` default false).
Use `Azure.Monitor.Query.Metrics` batch API when available, else `MetricsQueryClient` per-resource. Handle throttling.
Validate: unit tests for classification logic with synthetic metric series (idle, busy, sparse).
