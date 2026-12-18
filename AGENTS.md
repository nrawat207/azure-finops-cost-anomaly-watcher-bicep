# AGENTS.md
Primary instructions: `.github/copilot-instructions.md`. Orchestrator prompt: `.github/prompts/00-build-complete-repo.prompt.md`.
Custom agent: `.github/agents/finops-builder.agent.md`. Skills: `.github/skills/*/SKILL.md`.
Commands: `dotnet build && dotnet test` · `az bicep build --file infra/main.bicep` · `az bicep lint --file infra/main.bicep`.
