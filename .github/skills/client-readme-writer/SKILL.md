---
name: client-readme-writer
description: Writes client-ready README files for Azure reference architectures using a proven executive-first structure.
---
# Client README structure
Title + badges (Deploy to Azure, .NET, Bicep, Security) → blockquote **Executive Summary** (business problem + measurable outcome) →
1 Business Problem & Use Cases → 2 Solution Architecture (mermaid + decision highlights) → 3 Estimated Monthly Azure Cost (FinOps table with dev/prod and optimization levers) →
4 Quickstart (`azd up`) with prerequisites → 5 CI/CD with Azure DevOps (numbered, copy-paste) → 6 Configuration table → 7 Verify & sample output → 8 Repository structure (tree) → 9 Troubleshooting → Roadmap → "Need Help Implementing This in Production?" footer.
Style: outcome-first, ≤ 2 sentences per intro, tables over prose, every command in a language-tagged fence, no marketing fluff, costs labelled "estimate", no unverifiable claims.
Verification: run every command mentally against the repo; paths and parameter names must exist.
