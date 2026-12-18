# How to use this Copilot kit

1. Create an empty GitHub repo named `azure-finops-cost-anomaly-watcher-bicep` and copy this folder's contents into it (keep the `.github/` folder). Commit and push.
2. Open the repo in **VS Code** with GitHub Copilot Chat (agent mode enabled) — or use **Copilot coding agent** by opening a GitHub Issue titled
   *"Build the complete repo"* with the body `Follow .github/prompts/00-build-complete-repo.prompt.md` and assigning it to Copilot.
3. VS Code: open Copilot Chat → choose the **finops-builder** agent (or Agent mode) → type `/00-build-complete-repo` and press Enter.
4. Approve terminal commands as Copilot asks. It works through `BUILD_STATUS.md`. If it stops mid-way, run `/00-build-complete-repo` again; it resumes at the first unchecked step.
5. Run individual steps any time with `/03-arg-detectors`, `/06-bicep-infrastructure`, etc.
6. Review each commit; run the validation commands in `AGENTS.md`.

Tips: use a premium model for steps 06 and 07 (Bicep + pipelines), keep `.github/copilot-instructions.md` in sync with decisions, and let ADRs capture deviations.
The README in this kit is a reference draft that step 10 verifies against the real code.
