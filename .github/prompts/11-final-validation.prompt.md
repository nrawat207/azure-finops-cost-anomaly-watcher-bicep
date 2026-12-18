---
mode: 'agent'
description: 'Step 11 — Final validation, hardening, release checklist.'
---
Run and fix until clean: `dotnet build -warnaserror`, `dotnet test`, `az bicep build` + `lint` on all templates/params, YAML lint, markdown link check, secret scan.
Review: no hard-coded IDs/secrets; least-privilege RBAC; every param described; docs match code; `BUILD_STATUS.md` all ticked.
Produce `docs/release-checklist.md`, tag `v1.0.0` instructions, `CHANGELOG.md`. Perform a dry-run `what-if` against dev parameters (documented output if no subscription is available).
Finish with a summary of decisions, known limitations, and next steps.
