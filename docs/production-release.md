# Raqam — manual production releases with GitHub Actions

Production: https://raqam.runasp.net/ (MonsterASP.NET native IIS + Neon PostgreSQL). Source: https://github.com/moazam-attiq/Raqam. The owner controls production. No Docker, automatic production migrations or deployment on push.

## One-time setup

1. In [MonsterASP.NET Control Panel](https://admin.monsterasp.net/), select the **existing Raqam website** → **Deploy** → **Visual Studio access**. Enable WebDeploy. Confirm that the published app uses host-managed private environment variables, rather than settings embedded in `web.config` or the app files; keep the existing .NET 10 x64 runtime, domain, DB connection, Data Protection certificate and worker settings unchanged. Keep a current backup of the working website and database before the first new release.
2. In [Raqam repository settings](https://github.com/moazam-attiq/Raqam/settings/secrets/actions), open **Secrets and variables → Actions → New repository secret**. Make these four secrets using the WebDeploy card (not the MonsterASP account password or Neon credentials):

   | Name | Value from the hosting card |
   | --- | --- |
   | `WEBSITE_NAME` | Site ID (example `site12345`, not `raqam.runasp.net`) |
   | `SERVER_COMPUTER_NAME` | HTTPS WebDeploy server origin (example `https://site12345.siteasp.net:8172`; no `/msdeploy.axd` or query) |
   | `SERVER_USERNAME` | WebDeploy login (example `site12345`) |
   | `SERVER_PASSWORD` | WebDeploy password |

   Use the actual values, not these placeholders. Never paste the password into chat, source, commits or logs. Downloaded publish settings contain credentials; keep them private and outside the repository. Rotate the deployment password if it has been exposed. The workflow validates the documented HTTPS server format and does not bypass TLS certificate verification. If the portal shows a different endpoint format, verify it with provider support before adapting the workflow.
3. In GitHub settings, confirm Actions is enabled and that billing/usage is within your free allowance, with paid overages disabled or a zero-spend budget. Standard runners in public repositories are free; private repositories have usage/storage allowances. Stop if payment is required. Review workflow changes before merging and enable branch protections/restrict workflow write access where the plan permits. Use only trusted collaborators; repository secrets are available to workflows that can access them, not just this workflow.
4. If MonsterASP's separate automatic **Git deploy** integration is enabled, disable its automatic push deployment (do not enable it for this setup). The GitHub workflow is the only automated upload path; use the manual button to release.
5. Commit and push `.github/workflows/deploy-production.yml` to the default branch `main` (via a reviewed PR if branch protections require it). A workflow on a feature branch alone does not expose the manual run button on the default branch. Nothing is deployed just by pushing this workflow.

If SourceTree rejects a push of `.github/workflows/` with a workflow permission error, update the GitHub credential used by SourceTree with the narrowly scoped permission to write repository contents and workflows (a classic PAT needs `workflow` in addition to appropriate repository access; a fine-grained PAT needs Contents: read/write and Workflows: read/write for Raqam). Enter credentials privately in the Git client/keychain, never in commands or config committed to Git. Alternatively, use GitHub's web editor to add the reviewed workflow and pull it down before continuing.

## Every release

### 1. Review and push

Review the working tree and test results first. Run full frontend regression and backend tests against the **local development/test** database, especially if API or persistence code changed:

```sh
(cd frontend/raqam-web && npm run lint && npm test -- --maxWorkers=2 && npm run build)
(cd backend && dotnet test Raqam.sln)
git status --short
git diff --stat
git diff --check
```

Review untracked files too. Stage only intended source, tests and documentation (`git add -A` is appropriate only if all listed changes belong in the release). Then:

```sh
git diff --cached --stat
git diff --cached --check
git commit -m "feat: describe the reviewed change"
git push origin main
```

For a feature branch, push that branch and merge its reviewed PR into `main` instead. Do not force-push. Pushing to GitHub does not update the production site.

### 2. Handle the database manually

Compare `backend/src/Raqam.Infrastructure/Persistence/Migrations/` and the EF model against the **last successfully deployed commit** (not merely your current HEAD). The owner checks the production `"__EFMigrationsHistory"` when necessary. UI-only, workflow and documentation changes normally need no migration.

When migrations are needed:

```sh
bash backend/scripts/generate-release-schema.sh
```

This creates `dist/raqam-release-schema.sql` (idempotent SQL; no production connection). Review the exact release SQL, test it against an isolated database, back up the Neon production database and confirm that changes are compatible with the old live app or coordinate maintenance. The owner selects the correct Neon branch/database and manually applies the reviewed migration. Verify migration history. Never run local tests against production, commit the SQL/credentials, or add DB credentials to Actions. See [the deployment runbook](deployment.md) for TLS and backup requirements. If no migration is needed, skip SQL generation/application.

### 3. Manually run the workflow

Go to [GitHub Actions](https://github.com/moazam-attiq/Raqam/actions) → **Deploy Raqam to production** → **Run workflow**. Select `main`, tick the schema-readiness confirmation if all required migrations are applied (or none are needed), then click **Run workflow** again. Do not run with a stale or incorrect commit.

The workflow only listens for `workflow_dispatch`. It rejects non-main refs and missing confirmation. It runs frontend lint/Vitest, .NET domain tests (no DB), and the existing combined native publish + package verifier. No integration/API DB tests run in Actions; run those locally. It stores the validated ZIP for seven days, deploys its contents through Microsoft Web Deploy on a standard Windows runner, and checks `/health/live` and `/health`. Builds do not receive deployment secrets; only the upload step does. GitHub Actions are pinned to official release commits. Concurrent releases are serialized. No SQL is deployed or applied, and no credentials for Neon are used by Actions.

The native upload retains server-only files (and older static assets); package `web.config` and other shipped application files are overwritten, so keep runtime secrets/environment configuration outside shipped files. Web Deploy uses the AppOffline rule to release locked files; expect brief downtime, not a zero-downtime or atomic deployment. The workflow must pass certificate validation for the WebDeploy endpoint and both public health endpoints. The first real Actions run is required to validate host credentials, delegation/permissions and TLS.

### 4. Verify the production release

- Actions run is green, with both health checks reporting `Healthy`.
- Open https://raqam.runasp.net/ and verify the public page; scroll on desktop and mobile.
- Check https://raqam.runasp.net/health/live and https://raqam.runasp.net/health.
- Verify sign-in, `/dashboard`, and any changed feature with appropriate test data. Confirm the existing owner session/key ring, secrets and worker preferences remain intact.
- Record the deployed commit SHA and outcome in `.ai/PROGRESS.md`; save the successful artifact privately if needed for rollback. Artifact retention is only seven days. Do not report deployment as successful without verification.

## Recovery / troubleshooting

- **Run workflow missing:** confirm the workflow exists on the default branch, Actions settings permit it and you have repository write access.
- **Build/test failed:** no upload starts; fix the failure, commit/push, and trigger again. A frontend or domain test pass is not a substitute for full local API testing.
- **MSDeploy says “Unrecognized argument” and shows an extra quoted/escaped `-dest:` token:** PowerShell 7.3+ native argument passing is incompatible with MSDeploy's property-level quote syntax. The publish step now sets `$PSNativeCommandArgumentPassing = 'Legacy'` and quotes only the source/destination values. Push the corrected workflow and start a **new** workflow run from `main`; re-running the old job uses its original commit. No secret change is needed for this parsing error.
- **WebDeploy/authorization/TLS failed:** check the four secrets and the correct provider site, enabled WebDeploy, trusted certificate and supported TLS. Do not weaken TLS or add `-allowUntrusted`; if the endpoint is not trusted or remote deploy is unavailable, use the provider's secure ZIP fallback. If a password has an unsupported double quote/newline, rotate it privately to a strong compatible value. If Windows runner cannot find MSDeploy, use the ZIP fallback and check the runner image.
- **Upload interrupted/health failed:** check MonsterASP Overview and Event logs. If `app_offline.htm` remains after a failed run, use the Start action or remove only that file through the provider portal after ensuring no deploy is active. Do not expose credentials in diagnostic output. Do not auto-retry an unreviewed release or reset the database.
- **Rollback/fallback:** use a reviewed known-good ZIP from the Actions run artifact (extract the outer artifact first to obtain `raqam-native.zip`) or run `bash backend/scripts/publish-native.sh` on the corresponding reviewed commit locally. In the existing MonsterASP website's Files view upload/extract the ZIP contents to the application root `/wwwroot`, preserving private environment settings. Restart if needed and recheck health/auth. Confirm the older binary is compatible with the current DB schema before rollback. Only the owner may apply DB restore or cleanup after explicit review/backup. Old hashed static assets may accumulate with non-deleting deployment; clean them only after backup and when confirmed no longer in use.

## References

- [MonsterASP.NET GitHub Actions](https://help.monsterasp.net/websites/git-deploy/github-actions)
- [MonsterASP.NET Web Deploy command line](https://help.monsterasp.net/websites/deploy/command-line)
- [GitHub manually running a workflow](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow)
- [GitHub Actions billing and usage](https://docs.github.com/en/actions/concepts/billing-and-usage)
