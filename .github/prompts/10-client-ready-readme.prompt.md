---
mode: 'agent'
description: 'Step 10 — Client-ready README following the reference structure.'
---
Load skill `.github/skills/client-readme-writer/SKILL.md` and (re)write `README.md` at repo root. Start from the README already in the repo,
verify every command, path, parameter, and cost figure against the actual implementation, and fix any drift.
Required sections: badges + Deploy-to-Azure, Executive Summary, 1 Business Problem & Use Cases, 2 Solution Architecture (mermaid + decisions),
3 Estimated Monthly Azure Cost (FinOps), 4 Quickstart (`azd up`), 5 Azure DevOps CI/CD step-by-step, 6 Configuration, 7 Sample output & verification,
8 Detection logic, 9 Security, 10 Repository structure, 11 Troubleshooting, 12 Roadmap, Need Help footer (author placeholders retained).
Every setup step must be copy-paste runnable and testable by a newcomer in under 20 minutes.
