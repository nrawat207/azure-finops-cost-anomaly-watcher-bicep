---
name: finops-cost-estimation
description: How to estimate monthly cost of wasted Azure resources using the Retail Prices API with a fallback table. Use for ICostEstimator and pricing data.
---
# Cost estimation
Endpoint (no auth): `https://prices.azure.com/api/retail/prices?api-version=2023-01-01-preview&$filter=<odata>` — follow `NextPageLink`.
Filters:
- VMs: `serviceName eq 'Virtual Machines' and armRegionName eq '{region}' and armSkuName eq '{size}' and priceType eq 'Consumption'` → exclude `Spot`/`Low Priority` meter names and Windows rows when OS is Linux. Monthly = retailPrice × 730.
- Managed disks: `serviceName eq 'Storage' and productName eq 'Premium SSD Managed Disks' (or Standard SSD/HDD) and armRegionName eq '{region}'`; map size → tier (P10, E10, S10 …) using next-higher tier; Monthly = price per month meter.
- Public IP: `serviceName eq 'Virtual Network'` + `productName eq 'Public IP Addresses'` Standard static ≈ hourly × 730.
- NICs: $0 (report as hygiene finding, cost 0).
Cache 24h. If lookup fails or no match → use `pricing-fallback.json` (embedded; keys by sku/size, USD, last-reviewed date) and mark `CostSource = Fallback`.
All figures are **estimates**; label them in cards, reports, and README. Currency USD; allow `CurrencyCode` param for the API if configured.
