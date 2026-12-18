---
mode: 'agent'
description: 'Step 5 — Cost estimation, alert publishing, report writing.'
---
Load skill `.github/skills/finops-cost-estimation/SKILL.md` and implement:
- `RetailPriceCostEstimator` (Azure Retail Prices API, cached in `IMemoryCache` 24h) + `pricing-fallback.json` embedded fallback; every estimate labeled "estimate".
- `AppInsightsFindingPublisher`: emits `TrackEvent("FinOpsFinding")` per finding with custom dimensions and a `FinOpsScanSummary` event with totals. Use stable event names (the Bicep alert queries them).
- `TeamsWebhookPublisher` (only if `TeamsWebhookUrl` set): Adaptive Card summary (top 10 by cost, totals, link to report). Never log the URL.
- `BlobReportWriter`: writes `yyyy/MM/dd/scan-{runId}.json` and `.csv` to `finops-reports` using `BlobServiceClient` with Managed Identity.
Validate: unit tests for price lookup, fallback, card payload shape, CSV escaping.
