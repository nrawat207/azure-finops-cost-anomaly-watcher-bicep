---
mode: 'agent'
description: 'Step 1 — Scaffold repository structure, solution, tooling configs.'
---
Create the repo skeleton exactly as in `.github/copilot-instructions.md`:
1. `FinOpsWatcher.sln`; projects `src/FinOpsWatcher.Function` (Azure Functions isolated, net10.0) and `tests/FinOpsWatcher.Tests` (xUnit).
2. `Directory.Build.props` (nullable, `TreatWarningsAsErrors`, analyzers, `LangVersion=latest`), `Directory.Packages.props` (central package mgmt), `global.json`, `.editorconfig`, `.gitignore` (dotnet, bicep, azd `.azure/`), `.gitattributes`.
3. `azure.yaml` for azd: service `watcher` → host `function`, project `src/FinOpsWatcher.Function`, infra provider bicep at `infra/`.
4. `LICENSE` (MIT), `CONTRIBUTING.md`, `SECURITY.md`, `.github/dependabot.yml` (nuget, github-actions), `.github/pull_request_template.md`.
5. Empty folder placeholders with `.gitkeep` only where needed. Create `scripts/` with `bootstrap-devops.ps1` stub description (implemented in step 07).
Validate: `dotnet restore && dotnet build`.
