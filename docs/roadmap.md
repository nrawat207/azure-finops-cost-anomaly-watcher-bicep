# Roadmap

The current release detects and reports waste. It does not change resources. The items below are candidates for later releases, in rough priority order.

| Item | Why | Notes |
|---|---|---|
| Remediation with approval | Turns findings into action | Propose a change (deallocate, delete, resize). Require an approver to confirm each action. Keep it off by default. |
| Snapshot before delete | Makes deletion reversible | Take a managed disk snapshot, or export the IP and NIC configuration, before any delete. |
| Tag-based owner routing | Alerts reach the right team | Read an `owner` or `costCenter` tag and route alerts to that owner, with the current email as a fallback. |
| Windows licence-aware pricing | Fixes VM underpricing | Use Windows and Linux SKUs from the Retail Prices API. See [ADR 0008](./adr/0008-cost-alerting-reporting.md). |
| Management-group scale | Supports large estates | Enumerate subscriptions under a management group instead of a fixed list. |
| Trend reporting | Shows whether waste is growing | Compare reports across runs stored in blob storage. |
| More detectors | Covers more waste types | Candidates: unused App Service plans, empty load balancers, old disk snapshots. Each detector is one class and one KQL file. |

Items are not commitments. Each one needs its own design note in `docs/adr/` before work starts.
