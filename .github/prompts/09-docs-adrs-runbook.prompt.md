---
mode: 'agent'
description: 'Step 9 — Documentation set, ADRs, runbook.'
---
Create in `docs/`: `architecture.md` (mermaid diagrams: context, sequence of a scan, deployment topology), `detectors.md` (each detector: KQL, thresholds, false-positive notes, tuning), `configuration.md` (all app settings table), `security.md` (identity, RBAC, data handling, threat model), `cost-model.md` (monthly cost of the watcher itself per env, assumptions), `runbook.md` (operate, tune thresholds, handle alerts, troubleshoot 403/429/empty results, rotate Teams webhook), `azure-devops-setup.md` (from step 7), `faq.md`, `roadmap.md` (auto-remediation with approval, tag-based owner routing, snapshots-before-delete, management-group scale).
ADRs in `docs/adr/`: 0001 Flex Consumption, 0002 ARG over per-resource SDK calls, 0003 Managed Identity only, 0004 Retail Prices API + fallback, 0005 Alerts via App Insights + Action Group, 0006 azd + Azure DevOps dual deployment.
