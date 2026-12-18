---
name: azure-devops-pipelines
description: Patterns for Azure DevOps multi-stage YAML pipelines deploying Bicep and Azure Functions with environments, approvals and workload identity federation.
---
# Azure DevOps patterns
- Auth: ARM service connection using **Workload identity federation** (name via variable `azureServiceConnection`); no client secrets.
- Structure: `ci.yml` (validate) and `cd.yml` (deploy) + reusable `templates/`. Parameterize `environmentName`, `resourceGroupName`, `location`, `serviceConnection`.
- Stage skeleton:
```yaml
stages:
- stage: Deploy_Dev
  dependsOn: Build
  variables: [{ group: finops-watcher-dev }]
  jobs:
  - job: WhatIf
    steps:
    - template: templates/deploy-infra.yml
      parameters: { mode: whatif, environmentName: dev }
  - deployment: Deploy
    dependsOn: WhatIf
    environment: finops-watcher-dev      # approvals/checks on uat & prod environments
    strategy:
      runOnce:
        deploy:
          steps:
          - template: templates/deploy-infra.yml
            parameters: { mode: create, environmentName: dev }
          - template: templates/deploy-function.yml
          - template: templates/smoke-test.yml
```
- Deploy step: `AzureCLI@2` (scriptType `bash`) → `az deployment group create -g $(rg) -f infra/main.bicep -p infra/parameters/$(env).bicepparam`; capture outputs via `--query properties.outputs` and `##vso[task.setvariable]`.
- Function deploy: `AzureFunctionApp@2` or `az functionapp deployment source config-zip`; Flex Consumption supports `az functionapp deployment source config-zip` / `func azure functionapp publish`. Verify against current docs.
- Smoke test: fetch key with `az functionapp keys list`, call `/api/scan?dryRun=true`, assert HTTP 200 and JSON `runId`.
- Hygiene: pin task majors, `condition: succeeded()`, publish test results + coverage, `trigger: branches: include [main]`, `pr:` for validate-only, path filters for infra vs src.
- Required one-time ADO setup (document it): service connection, 3 environments with approvals, variable groups, pipeline permissions.
