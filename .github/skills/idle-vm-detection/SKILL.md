---
name: idle-vm-detection
description: Heuristics and implementation guidance for detecting idle Azure VMs from Azure Monitor metrics. Use when building or tuning IdleVmDetector.
---
# Idle VM detection
Signals (lookback default 7 days, 1h grain): `Percentage CPU` (Average, Maximum), `Network In Total`, `Network Out Total`, `Disk Read Bytes`, `Disk Write Bytes`.
Idle = avgCpu < 5 **and** maxCpu < 15 **and** avg network < 1 KB/s **and** ≥ 80% metric-point coverage.
Confidence: High (≥95% coverage, all signals idle), Medium (80–95%), Low (<80%) → Low is reported in the JSON report but never alerted.
Exclusions: tag `finops-exempt`; VMs younger than lookback; optional `SkipProdTagged`.
Pitfalls: bursty batch VMs (low avg, high max) are protected by the max-CPU rule; memory is not available without guest agent — state this limitation in docs.
Implementation: metrics are per-resource and regional; batch by region/subscription, cap concurrency (default 8), retry on 429 with jitter, never fail the whole scan on one VM.
Cost estimate: VM Linux/Windows pay-as-you-go hourly price × 730 from Retail Prices API (`serviceName eq 'Virtual Machines'`, `armSkuName`, `armRegionName`, `priceType eq 'Consumption'`).
