---
mode: 'agent'
description: 'Step 7 — Azure DevOps multi-stage YAML pipelines and bootstrap scripts.'
---
Load skill `.github/skills/azure-devops-pipelines/SKILL.md`. Create:
- `.azuredevops/ci.yml` (PR + main trigger): restore, build, test with coverage publish, `az bicep lint/build`, publish function zip + `infra` as pipeline artifacts, secret scan step (gitleaks container or script).
- `.azuredevops/cd.yml`: stages `Build` → `Deploy_Dev` → `Deploy_UAT` → `Deploy_Prod`; each deploy stage = `what-if` job then `deployment` job targeting an Azure DevOps **Environment** (approvals/checks configured on UAT/Prod), deploys Bicep (`AzureCLI@2` with `az deployment group create`), then publishes function zip (`az functionapp deployment source config-zip` or `AzureFunctionApp@2`), then smoke test (`GET /api/scan?dryRun=true` using function key fetched at runtime).
- `.azuredevops/templates/`: `build-dotnet.yml`, `bicep-validate.yml`, `deploy-infra.yml`, `deploy-function.yml`, `smoke-test.yml`; variable groups documented, not committed.
- `scripts/bootstrap-devops.ps1`: creates resource groups per env, an Entra app/federated credential for the ADO service connection (workload identity federation), assigns Contributor on RG + User Access Administrator (needed for RBAC modules); prints values to configure the ADO service connection.
- `docs/azure-devops-setup.md`: click-by-click guide (project, repo import, service connection, environments + approvals, variable groups, first run).
Validate: YAML schema-sane (indentation, template params), pipeline `parameters` typed, no secrets inline.
