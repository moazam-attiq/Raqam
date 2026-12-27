# Raqam project instructions

## Start of work
- Read `.ai/CONTEXT.md`, then the active milestone/checklist and relevant project decisions as described there. Preserve existing user changes; verify the actual Git state before acting.
- Follow the established local-first approach, same-origin native ASP.NET Core + React hosting and zero-cost/no-card/no-Docker constraints.

## Required end-of-work handoff
After every completed implementation or change set (including UI-only changes), provide:
1. A brief summary and the tests/checks actually run, with any failures or limits.
2. A suggested Git commit message and exact safe commands to review, stage, commit and push the relevant files. The owner performs Git operations unless explicitly authorizing otherwise.
3. A clear **Database migrations: required / not required / needs verification** statement. Inspect EF migration files/model changes against the deployed release; never assume a migration has been applied. The owner reviews, backs up and applies any production schema changes manually. Never run a production migration from an automated workflow, app startup or an agent session.
4. A **Production deployment** reminder: once the reviewed changes are merged/pushed to `main`, open GitHub Actions → **Deploy Raqam to production** → Run workflow → choose `main` → confirm schema readiness → Run workflow. Verify both health checks and smoke-test the changed screens at https://raqam.runasp.net/. See `docs/production-release.md` for setup, troubleshooting and fallback steps.
5. Update `.ai/TASKS.md` and `.ai/PROGRESS.md` as appropriate. Mark manual deployment/migration as complete only after the owner confirms or it is independently verified.

Do not auto-deploy on push, use production DB credentials in GitHub Actions, expose hosting secrets, or make paid infrastructure changes. Do not claim a successful release until deployment and health checks have actually passed.
