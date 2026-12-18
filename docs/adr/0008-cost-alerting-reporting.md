# ADR 0008: Cost estimation, alerting and reporting

## Status
Accepted

## Context
Step 05 prices each finding, publishes the results to Application Insights and Teams, and writes JSON and CSV reports to blob storage. Pricing must work when the Retail Prices API is unavailable.

## Decision
- Pricing uses the public Azure Retail Prices API (`https://prices.azure.com/api/retail/prices`, version `2023-01-01-preview`). Results are cached for 24 hours per filter in `IMemoryCache`. Failures are not cached.
- Disk prices use the "{tier} LRS Disk" storage meter, not the "Disk Mount" meters. Tier mapping: Premium_LRS to P, StandardSSD_LRS to E, Standard_LRS to S. Disks use the smallest tier that fits the size. ZRS, Ultra and PremiumV2 have no mapping and use the fallback.
- Public IPs use the Standard static IPv4 hourly rate multiplied by 730 hours.
- VMs use the cheapest Linux on-demand "1 Hour" rate. Spot, low-priority and Windows meters are excluded. `WasteFinding` does not carry the OS, so Linux pricing is assumed. Windows VMs are therefore underpriced.
- NICs have no price and are reported with cost 0 and `CostSource = None`.
- When the API fails, times out or returns unexpected JSON, the estimator uses `pricing-fallback.json` (embedded). Those prices are approximate and were written from memory. Each finding records `CostSource` (`RetailApi`, `Fallback` or `None`).
- Only URLs on `prices.azure.com` over HTTPS are followed for paging, with a maximum of 20 pages.
- The App Insights publisher emits `FinOpsFinding` per finding and one `FinOpsScanSummary` event. Tags are omitted to avoid leaking owner or cost-center values. The AI SDK 3.2.0 `TrackEvent` has no numeric overload, so numbers are sent as invariant strings. KQL alerts must cast with `todouble(customDimensions.estimatedMonthlyCostUsd)`.
- The Teams card excludes Low-confidence findings and findings below `MinMonthlyCostUsdToAlert`. It is sorted by cost and capped at 10 facts. Totals are labelled as a list-price estimate, not a billing figure. The webhook URL is never placed in an error message.
- Reports are written to `yyyy/MM/dd/scan-{runId}.{json|csv}` in the configured blob container. Writers run after publishers, so the Teams link uses the deterministic path. CSV uses CRLF line endings and prefixes `= + - @` values with an apostrophe to block formula injection.

## Consequences
- The report container is private and no SAS token is generated. The Teams "View full report" link works only for users with storage access. Use a SAS or a private endpoint if the link must be opened by others (documented in step 09).
- Fallback prices and the Linux assumption can drift from list prices. The bundled JSON carries a `lastReviewed` field that is currently null.
- The VM filter and exclusions are not verified against the live API. The disk E and S meter names are not verified either. These are candidates for an integration check.
- Unit tests cover selection rules, fallback lookup, CSV escaping and Teams eligibility. The HTTP estimator and blob writer are not exercised against live services.
