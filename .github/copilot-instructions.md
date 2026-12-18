# Copilot Repository Instructions — azure-finops-cost-anomaly-watcher-bicep

## Mission
Build and maintain a **lightweight, plug-and-play FinOps accelerator** that deploys an Azure Function plus
Azure Resource Graph (ARG) queries to automatically detect cost-leaking **orphaned resources** (unattached disks,
orphaned public IPs/NICs) and **idle / wasteful VMs**, estimate the monthly waste in USD, and alert the owners.
Everything is deployed with **Bicep** and **Azure DevOps YAML** pipelines (and `azd up` for quickstart).

## Autonomy rules (read first)
- You are an autonomous builder. Do NOT stop to ask questions for things specified here; make a sensible,
  documented decision and record it in `docs/adr/`.
- Work through `.github/prompts/00-build-complete-repo.prompt.md` step by step. After each step update
  `BUILD_STATUS.md` (checklist) and run the validation commands for that step.
- Never leave TODO placeholders in shipped code. Placeholders are allowed ONLY for author links in the README.
- Each step must leave the repo in a building, tested state (`dotnet build`, `dotnet test`, `az bicep build`).

## Tech stack (fixed decisions)
| Area | Decision |
|---|---|
| Function runtime | Azure Functions, **.NET 10 isolated worker** (fallback .NET 8 LTS if region/SKU lacks .NET 10; record in ADR) |
| Hosting plan | **Flex Consumption (FC1)** — scale to zero, managed-identity storage access |
| Triggers | `TimerTrigger` (daily, configurable CRON) + `HttpTrigger` (on-demand scan, Function-key protected) |
| Data source | Azure Resource Graph via `Azure.ResourceManager.ResourceGraph`, Azure Monitor Metrics via `Azure.Monitor.Query` |
| Auth | **System-assigned Managed Identity only**. No secrets, no connection strings with keys |
| Cost estimate | Azure Retail Prices API (public, unauthenticated) + bundled fallback price table |
| Alerting | App Insights custom events + Azure Monitor scheduled-query alert + Action Group (email) + optional Teams webhook (Adaptive Card) |
| Report store | Blob container `finops-reports` (JSON + CSV per run) |
| IaC | Bicep (modular), `.bicepparam` per environment, subscription-scope RBAC module |
| CI/CD | Azure DevOps multi-stage YAML, templates in `.azuredevops/templates/`, workload-identity-federation service connection |
| Tests | xUnit + FluentAssertions + NSubstitute; Bicep lint/what-if in CI |

## Repository layout (must match)
```
├── azure.yaml                      # azd definition
├── infra/                          # main.bicep, modules/, parameters/{dev,uat,prod}.bicepparam
├── src/FinOpsWatcher.Function/     # Function app (Functions/, Services/, Queries/, Models/, Options/)
├── tests/FinOpsWatcher.Tests/      # unit tests
├── .azuredevops/                   # pipelines + templates
├── .github/                        # Copilot instructions, prompts, agents, skills
├── docs/                           # architecture, runbook, security, cost, ADRs
├── scripts/                        # PowerShell/bash helper scripts (bootstrap, smoke test)
├── README.md  BUILD_STATUS.md  LICENSE  CONTRIBUTING.md  SECURITY.md
```

## Coding conventions
- C#: nullable enabled, `TreatWarningsAsErrors`, file-scoped namespaces, records for DTOs, `async`/`CancellationToken` everywhere,
  DI via `IOptions<T>`, no static state. Structured logging with `ILogger` message templates.
- Every detector implements `IWasteDetector` and returns `IReadOnlyList<WasteFinding>`; adding a detector = 1 class + 1 DI line.
- KQL lives in `Queries/*.kql` embedded resources (not inline strings) so it is reviewable and unit-testable.
- Resilience: ARG paging via `$skipToken`, retry/back-off on 429, per-subscription isolation (one failure must not abort the run).
- Tag opt-out: resources with tag `finops-exempt` (any value) are never reported.
- Bicep: one module per concern, `@description` on every param, `@allowed`/`@minLength` where useful, outputs for ids/names,
  consistent naming `${prefix}-${workload}-${env}-${resourceType}`, tags `workload`, `env`, `owner`, `costCenter`, `managedBy=bicep`.
- No hard-coded subscription IDs, tenant IDs, emails, or secrets anywhere.
- Least privilege: Function identity gets **Reader** + **Monitoring Reader** at the scan scope only; storage data roles at account scope.

## Definition of Done (per step)
1. Code/IaC compiles; `dotnet test` and `az bicep build` pass.
2. New behavior has unit tests; KQL has a syntax/shape test.
3. Docs updated (README section and/or `docs/`).
4. `BUILD_STATUS.md` ticked and ADR added for any non-obvious decision.
5. Conventional Commit message used (`feat:`, `fix:`, `docs:`, `chore:`, `ci:`).

## Security guardrails
- Secure defaults: HTTPS only, TLS 1.2+, FTPS disabled, storage public blob access disabled, shared-key access disabled.
- Secrets (Teams webhook) only via Key Vault reference or app setting populated by pipeline secret variable; never commit.
- Add `SECURITY.md`, dependabot config, and secret-scanning friendly patterns.
