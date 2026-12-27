# TASKS.md — Current milestone checklist

## M10 — Deployment and production hardening

Source: spec §§8, 9.1–9.7, 10, 11 Phase 10, 16. Opened 2026-12-27 after
user-confirmed M9 acceptance: 269/269 API and 446/446 frontend tests.
User confirmed both portals configured, site https://raqam.runasp.net/ and ten hosted migrations applied. User uploaded the Windows certificate fix; both health endpoints Healthy and sign-in succeeded at hosted HTTPS URL. Remaining host acceptance and operations remain owner-side. User requires native hosting, no Docker, zero charges (including verification), no card, no paid domain (D080).

### Part 1 — Packaging and dependency security

- [x] Archive M9 checklist; record user acceptance and open M10.
- [x] Patch affected Identity/EF Core/OpenAPI/tool/test packages to aligned 10.0.16; pin MVC Testing and enforce the shared runtime minimum in production. Advisories B005, D078. No audit suppression.
- [x] Supersede Docker/Render packaging: removed generated Docker files and added native publish script staging the combined React SPA/API, with same-origin routing, production-only security headers and no automatic migrations. Optional Vercel config retained but split hosting not validated.
- [x] JSON/XML and diff checks; official package versions/advisories verified. User restored patched packages and confirmed both shared runtimes at 10.0.16.
- [x] User installed patched .NET and ASP.NET Core shared runtimes 10.0.16; verified on Mac. Local dotnet-ef 10.0.16. SDK remains 10.0.402.
- [x] User confirmed 701/701 backend solution tests passed, no failures/skips, and NuGet vulnerability audit reports no vulnerable packages in all six projects (2026-12-27).
- [x] Frontend regression exercised 448 cases: 447 passed in full run, one 5s timeout passed on isolated unchanged rerun.
- [x] Clean full frontend suite: 456/456 tests passed after the homepage/routing changes.
- [ ] Explicit local migration confirmation.
- [x] Native Release publish built with locally restored dependencies; portable DLL-only output targeting both .NET 10.0.16 shared frameworks, native IIS configuration, Windows x64 QuestPDF assets, same-origin compiled SPA and Web Push static files. Package verifier and ZIP integrity check passed; generated `dist/raqam-native.zip` (43 MiB).
- [x] User confirmed hosted native startup, health/readiness and login after Windows certificate fix; B007 resolved.
- [x] Owner reports hosted smoke including native PDF/XLSX passed.
- [ ] Monitor actual memory/usage and free-tier quotas under normal use.

### Part 2 — Production security configuration

- [x] Same-origin native frontend/API strategy with no custom domain/CORS dependency, exact allowed host and HTTPS origin, verified DB TLS, trusted peer forwarding, secure host-only session/2FA/CSRF cookies, production origin checks and enforced login limiter. Verify on actual host separately.
- [x] Database-backed Data Protection key ring with framework certificate encryption, protected XML repository, startup gate and AddDataProtectionKeys migration; no paid persistent disk.
- [x] User-confirmed 309/309 API tests (zero errors/skips), including the production security and certificate restart test, 2026-12-27.
- [ ] Explicitly confirm local migration applied; verify actual DB-backed key persistence/backup/restore and different keys for each environment.
- [x] HTTPS security headers/CSP, no-store API/health, generic lightweight liveness, production exception logging and one-time seed gate; externalized pre-paint script for CSP.
- [x] First hosted startup and owner login confirmed by user.
- [x] Owner reports Steps 1–4 completed: debug/bootstrap cleanup, restart/session, Neon row checks, TOTP, dummy flows and exports; exact counts/results not shared.
- [ ] Final actual host security and backup/restore acceptance.

### Part 3 — Hosting and operations (user actions)

- [x] Research: Render does not support native .NET and free services sleep; MonsterASP.NET advertises free native .NET 10/no card but idles after 30 minutes; Neon Free advertises no card, Vercel Hobby optional.
- [x] User confirmed accounts created on both MonsterASP.NET and Neon.
- [x] User confirmed both portals configured, supplied website URL https://raqam.runasp.net/ and confirmed all ten migrations applied.
- [ ] Confirm Free plans/terms and verify actual HTTPS/runtime (modern .NET, x64, patch >=10.0.16), outbound connectivity and private environment settings; no paid upgrade. Keep hosted secrets private.
- [x] Release schema generator and idempotent SQL produced from actual Release EF migration assembly offline; snapshot matched, no database touched. Offline schema regeneration with patched 10.0.16 runtime matched existing SQL byte-for-byte. Standard EF command stalled in sandbox; user-side invocation remains optional verification.
- [x] Owner reports ten hosted EF migrations completed.
- [ ] Verify actual database TLS connection, backup policy, isolated restore drill and production readiness runbook acceptance.
- [ ] Owner requested enabling both built-in workers; verify awake-time operation. Free idle timeout and Premium-only scheduled jobs prevent guaranteed 24/7. No public scheduler bypass/artificial keepalive, no paid upgrades.
- [x] User explicitly approved optional closed-portal Web Push (D079); implemented protected owner-scoped browser subscriptions, deduplicated durable queue, background evaluation/delivery and retries, provider allowlist and opt-in/opt-out UI, notification-only service worker and manifest; generated AddWebPush migration.
- [x] Frontend build, lint and 30 focused tests passed; offline EF scaffold generated the two-table migration using locally cached dependencies.
- [x] User restored Web Push and patched packages, applied dev migration and configured VAPID credentials; confirmed all 287 API tests passed after CSRF fixture correction and received a real push with the portal tab closed (2026-12-27). Local acceptance on the existing 10.0.13 runtime does not waive the runtime security gate.
- [ ] Verify disable/sign-out revocation and additional target browser/device behavior (full frontend regression now 456/456).
- [x] Configured certificate and persisted key ring passed startup self-check (user reports host healthy/login).
- [x] Owner confirms restart/session persistence and key count check.
- [ ] Configure unique hosted VAPID keys and enable/test awake-time push and recurring delivery (owner action). Reliable overnight delivery is not guaranteed on sleeping free plans. Email remains out of scope.

### Part 4 — Acceptance

- [ ] User deploys and verifies HTTPS, authentication, TOTP/recovery, core financial flows, owner isolation, reports/exports, responsive/accessibility audit and no secret exposure.
- [ ] Run critical correctness, security and end-to-end checks; verify backup/restore and scheduler reliability.
- [ ] User confirms production acceptance. Close M10; no automatic commit/push/deploy by AI.

### User-requested public homepage (D081)

- [x] Add static project overview, feature descriptions, tech stack, creator attribution, light/dark theme and confirmed public contact links.
- [x] Move authenticated dashboard to /dashboard; update sign-in redirect, shell navigation, sign-in home link, PWA manifest and route tests.
- [x] Public 404 with home and protected dashboard links; no API calls on root or unknown frontend URLs.
- [x] Owner confirmed creator name and all seven public links: Instagram, LinkedIn, Facebook, GitHub, WhatsApp, email, and portfolio. Added exact supplied destinations.
- [x] Frontend production build, clean lint and full Vitest regression: 33/33 files, 456/456 tests. Vite reports a non-blocking >500 kB bundle size advisory.
- [x] Assistant verified the sticky header and navigation on local browser at 1440, 390 and 320px; no horizontal overflow.
- [ ] Owner deploys and visually verifies the homepage on the hosted site.

### Manual GitHub Actions releases (D082)

- [x] Add workflow_dispatch-only native release workflow, migration-readiness confirmation, build/package checks, secure Web Deploy, release artifact and health checks.
- [x] Correct package verifier for `/dashboard` PWA start URL; local Release ZIP rebuilt and verified.
- [x] Add root `AGENTS.md` end-of-work handoff and `docs/production-release.md` instructions.
- [x] Owner configured secrets and pushed the workflow; supplied first-run Web Deploy log. Since the deploy job downloaded the build artifact and reached MSDeploy, preceding CI build/test/package job passed.
- [x] Correct MSDeploy native argument quoting in PowerShell 7 using Legacy mode; YAML/static checks pass.
- [ ] Owner pushes the corrected workflow and starts a new manual run from main. Confirm Web Deploy authentication/TLS, both health checks and hosted homepage. Free-tier limits remain applicable.
