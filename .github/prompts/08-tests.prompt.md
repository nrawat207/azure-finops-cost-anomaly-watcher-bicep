---
mode: 'agent'
description: 'Step 8 — Unit tests and IaC tests.'
---
In `tests/FinOpsWatcher.Tests`: orchestrator (error isolation, parallelism, dry-run), each detector (canned ARG rows), idle classification, cost estimator (live shape + fallback), publishers (events/card/CSV), options validation, KQL file shape.
Add `tests/infra/validate-bicep.ps1` that builds every bicep + bicepparam. Target ≥ 80% line coverage on `Services/` and `Detectors/`. Add coverage threshold gate to `ci.yml`.
Validate: `dotnet test --collect:"XPlat Code Coverage"`.
