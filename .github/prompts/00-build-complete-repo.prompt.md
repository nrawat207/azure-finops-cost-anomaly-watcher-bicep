---
mode: 'agent'
description: 'MASTER PROMPT — builds the entire azure-finops-cost-anomaly-watcher-bicep repo end to end by running prompts 01-11 in order.'
---
# Master Build Prompt

You are the **finops-builder** agent. Deliver the COMPLETE repository described in `.github/copilot-instructions.md`.
Do not wait for further instructions. Execute steps in order; each step has its own prompt file you must open and follow.

## Objective
Lightweight Bicep accelerator that deploys an Azure Function and Azure Resource Graph queries to automatically detect
cost-leaking orphaned disks and idle VMs. Plug-and-play FinOps alerting for proactive Azure cloud waste reduction.

## Step 0 — Create `BUILD_STATUS.md`
```
- [ ] 01 Scaffold repo
- [ ] 02 Function core (models, options, DI, orchestrator)
- [ ] 03 ARG detectors (orphaned disks/IPs/NICs, stopped-not-deallocated VMs)
- [ ] 04 Idle VM detector (Azure Monitor metrics)
- [ ] 05 Cost estimation + alerting + reporting
- [ ] 06 Bicep infrastructure (+ parameters, RBAC)
- [ ] 07 Azure DevOps pipelines
- [ ] 08 Tests
- [ ] 09 Docs, ADRs, runbook
- [ ] 10 Client-ready README
- [ ] 11 Final validation & hardening
```

## Execution loop
For N in 01..11: open `.github/prompts/NN-*.prompt.md` → implement → validate → tick `BUILD_STATUS.md` → commit.
If a validation fails, fix it before continuing. If a tool/SDK version is unavailable, pick the closest stable option and write an ADR.

## Global acceptance criteria (the repo is DONE when all are true)
1. `dotnet build` and `dotnet test` succeed with zero warnings.
2. `az bicep build --file infra/main.bicep` succeeds for dev/uat/prod parameter files; `az bicep lint` is clean.
3. `azd up` deploys the complete solution into an empty resource group/subscription with no manual portal steps except granting
   the Azure DevOps service connection (documented).
4. Azure DevOps pipelines: CI (build+test+lint+what-if on PR) and CD (dev → uat → prod with approvals).
5. A manual HTTP trigger `GET /api/scan?dryRun=true` returns JSON findings; the timer scans daily.
6. Findings produce: App Insights events, blob JSON/CSV report, Azure Monitor alert → Action Group email, optional Teams card.
7. README.md is client-ready per prompt 10; docs folder complete; no secrets or real IDs committed.
