---
applyTo: "infra/**/*.bicep,infra/**/*.bicepparam"
---
- Follow `.github/skills/bicep-module-standards/SKILL.md`.
- Use latest stable API versions; add `@description`; no secrets in outputs; use `existing` for references.
- Run `az bicep lint` and `az bicep build` after edits. Keep modules < 200 lines.
