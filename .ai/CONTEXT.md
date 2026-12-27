# CONTEXT.md — Read this first when resuming

**Release workflow (D082, 2026-12-27):** root `AGENTS.md` requires an end-of-work Git, migration and deployment reminder. See `docs/production-release.md`. Owner configured the four secrets and pushed the workflow; first run reached Web Deploy but failed on PowerShell 7 native argument quoting before upload. Corrected the MSDeploy invocation to use Legacy argument passing; new owner-triggered run and hosted verification pending. No production migration or deployment performed by the assistant.

## Project summary

Raqam is a single-user, PKR-first personal finance web app: accounts,
income/expense/transfer transactions, categories, budgets, CSV import,
dashboard and reports, recurring transactions, savings goals, lent/borrowed
tracking, in-app notifications, CSV/XLSX/PDF exports, and backup/restore
procedures. Planned as a layered modular monolith: ASP.NET Core (.NET 10) API,
PostgreSQL, React + TypeScript + Vite + Tailwind frontend, hosted on
native same-origin .NET + PostgreSQL on verified free/no-card hosting (D080).

**Latest frontend update (session 42, 2026-12-27; D081):** public static
project homepage at /; authenticated dashboard moved to /dashboard. Public 404
has home/dashboard actions; login preserves deep links/defaults to dashboard;
installed app launches /dashboard. Owner confirmed creator name and all seven public contact destinations
(Instagram, LinkedIn, Facebook, GitHub, WhatsApp, email, portfolio); all included. Full frontend suite 456/456, build and lint pass. Local browser visual
acceptance and user-operated re-deploy remain pending.

**Hosted state (session 39, 2026-12-27):** user confirmed hosted health
and login after the Windows MachineKeySet + EphemeralKeySet fix. Live
test site https://raqam.runasp.net/ and ten hosted migrations; both
health endpoints Healthy. B007 resolved. M10 remains open: owner removes
bootstrap email/password, disables debug, verifies signed-in session and
DB key ring across restart, TOTP/recovery, dummy finance flows, native
exports, free limits and backup/restore, awake-time scheduled work and
Web Push. Keep real data off until acceptance. No charges or Docker.

**Earlier state (session 33, 2026-12-27):** M0–M9 accepted; M10 in progress.
User confirmed 309/309 local API tests including production security and
certificate restart. Native Release package built and validated offline:
`dist/raqam-native.zip` (43 MiB), paired `dist/raqam-release-schema.sql`
(47 KiB, idempotent, Release snapshot matched, no DB accessed). Production
shared runtimes require 10.0.16 or newer patched .NET 10; user installed
both 10.0.16 runtimes and they were verified on Mac. Offline Release schema
regeneration on patched runtime matched existing SQL. Standard EF command
stalled in sandbox; real production startup remains pending. No Docker, fees, verification charges, card or paid
domain. User confirmed 701/701 backend tests and clean direct/transitive audit on all six projects, and both provider accounts created. User now confirms both portals configured and all ten hosted migrations complete; supplied https://raqam.runasp.net/. No independent HTTPS result (sandbox DNS/web unavailable). Next: owner verifies valid HTTPS/runtime and Free plans, sets private environment config with direct VerifyFull PostgreSQL and protected key ring, uploads verified ZIP, removes bootstrap credentials, tests native smoke/restart/export/restore. No application deployment confirmed yet. Free sleep prevents guaranteed
continuous notifications. See TASKS.md and docs/deployment.md.

**Earlier state (session 25):** M0–M9 accepted by user. M9 reports/CSV/XLSX/PDF, notifications inbox/desktop/mobile bell, preferences, foreground and relevant mutation refresh complete. User confirmed 269/269 local API tests and 446/446 frontend tests, everything works. M10 opened; M9 archived in TASKS-M9.md. Production API Dockerfile, restricted build context, Vercel SPA routes and baseline headers, and aligned Microsoft .NET 10.0.16 packages/tool prepared (B005/D078). Installed runtime in this environment 10.0.13; patched NuGet packages not cached and DNS blocked, so user must install fixed supported runtime/SDK, restore and test. No deploy, no commit, no new migration. Runtime and native QuestPDF Linux/container smoke are user-side. Domain/cookie strategy, durable data-protection keys, reverse-proxy trust, hosting availability, backups and restore are outstanding. User asked about notifications with portal closed; current product is foreground in-app only; optional delivery decision requested, separate from M10 original scope. See TASKS.md and docs/deployment.md.

**Latest direction (D080, 2026-12-27):** user requires no Docker and absolutely
no fees or payment card even for signup/verification. Implemented native same-
origin publish and production hardening: strict HTTPS/host/PG TLS, DB-backed
certificate-encrypted DataProtection key ring, migration AddDataProtectionKeys,
safe headers, cookies, proxy trust, liveness and bootstrap. Backend/test
builds and frontend build/lint pass. Direct 21 checks (including HTTP security headers and model snapshot)
passed; certificate restart check blocked by sandbox macOS keychain. User still
must install supported runtime, apply migration, run tests, and native smoke.
MonsterASP.NET Free is a no-card candidate but goes idle after 30 minutes;
Render doesn't provide native .NET; Neon Free remains candidate. No continuous
worker execution guarantee on sleeping free plans. No provider signup/deploy.

**Latest user acceptance (2026-12-27):** 287/287 API tests passed after
the test-only CSRF fixture correction, and user confirmed receiving a real
Web Push notification with the portal closed. Local VAPID setup and migration
completed. Runtime update to supported fixed .NET 10 patch is still outstanding.
Next: M10 Part 2 production security/configuration (same-site HTTPS, explicit
trusted proxy/host/CORS policy, persistent protected DataProtection keys,
secret and health/log hardening), plus local container smoke, production hosting
and backup/restore acceptance. Verify opt-out/sign-out and additional devices
separately; these were not explicitly confirmed.

**Session 26 update:** User approved Web Push and confirmed installed runtimes
are still 10.0.13. Implemented opt-in subscriptions, durable per-alert/device
delivery records, owner-scoped background evaluator, generic payload,
notification-only service worker, browser preferences and sign-out revocation.
AddWebPush migration scaffolded using cached EF dependencies; no migration
applied. Frontend build/lint and 30 focused tests passed. Patched runtime and
actual WebPush/EF package restore, full backend validation, real-device
closed-tab acceptance and production hosting/data protection remain pending.
See deployment section 5 and D079.

Prior state: **as of 2026-11-30 (session 9):** M6 Parts 0 to 4 are complete (453 backend tests
pass, user output); the next step is Part 5, the import screens. Older note: **state as of 2026-11-23 (session 8):** M0–M5 are complete (M4 and M5 closed on the user's confirmation; 251 backend and 354 frontend tests
pass). M6 (CSV import) is in progress: decisions D056–D060 are recorded; the Domain model, `ImportService`, repository, tables and the
`AddImports` migration are written and applied (299 domain tests pass; the rest reported working by the user); next is the API controller,
sample files and API tests, then the screens (`TASKS.md` Part 4 onward). Older note from 2026-11-20 (session 7): M5 was in progress. Older
note, kept for the history below it — **state as of 2026-11-11 (session 6):** M0, M1, M2 and M3 are complete.
`backend/Raqam.sln` has the four source projects plus `Raqam.Domain.Tests` and
`Raqam.Api.Tests`. The API has cookie authentication with TOTP 2FA, and the
accounts, categories and transactions endpoints with ledger-based balances,
backed by PostgreSQL migrations. `frontend/raqam-web` is still the Vite skeleton
(no feature). M4 (core frontend) was opened in session 6 and its Part 0
decisions are recorded (D037–D040); implementation starts at `TASKS.md` Part 1.

## How to determine current state

Read in this order:

1. `.ai/PROJECT.md` — what Raqam is, scope, business rules, architecture.
2. `.ai/ROADMAP.md` — milestones and which one is active.
3. `.ai/TASKS.md` — the checklist for the active milestone.
4. `.ai/PROGRESS.md` — what actually happened, newest first.
5. `.ai/BLOCKERS.md` — what is blocked or needs the user.
6. `.ai/DECISIONS.md` — decisions that must not be silently reversed.

For requirement detail, read `docs/raqam-project-specification.md`. It is the
authoritative scope; the `.ai/` files summarize it and track state against it.

Then verify against reality before trusting any of it: list the repository,
check `git status` and `git log`, and confirm that what `.ai/` says exists
actually exists.

## Current milestone

The active milestone is the one marked `[~]` in `ROADMAP.md` and named under
"Current milestone" at the bottom of that file. `TASKS.md` must describe the
same milestone. If they disagree, stop and reconcile them using `PROGRESS.md`
and the repository before doing anything else.

## Session continuation rules

- Continue the active milestone. Do not start a later milestone or unrelated work.
- Do not exceed the scope in `PROJECT.md`. Deferred items need explicit user approval.
- Read `BLOCKERS.md` before starting; do not work around a blocker that needs the user.
- Read `DECISIONS.md` before proposing any architectural change. Changes are made by appending a new decision that supersedes the old one, never by editing history.
- Open technical decisions (table in `PROJECT.md`) are made at their phase, with the user, and then recorded.
- Verify before declaring anything complete. Code existing is not verification. A milestone becomes `[x]` only when its exit criteria were actually checked.
- Record manual actions as done only after the user confirms them.
- At the end of every session: update `TASKS.md`, add a `PROGRESS.md` entry, and update `ROADMAP.md` / `BLOCKERS.md` / `DECISIONS.md` if they changed.

## Working agreement (spec §13 — how the user wants the work done)

Raqam is a learning-friendly engineering exercise, not a block of generated
boilerplate.

- Work in small steps, usually one or two terminal commands at a time.
- Explain what each command does and why it is needed.
- Ask for command output before proceeding when the next step depends on it.
- Inspect the existing folder before creating, deleting, or restructuring files; never overwrite an existing project without checking its contents.
- Diagnose errors before proposing broad changes.
- Avoid unnecessary package installations; add a dependency only when its phase needs it.
- Explain trade-offs when selecting libraries or hosting services.
- Make Git commits at meaningful milestones (examples in spec §13.1, e.g. `chore: initialize Raqam solution structure`).
- Keep README and architecture notes current.

## Important project conventions

These come from the specification. Only the package boundaries, the controller style (D010), and the `/api/v1` route prefix are embodied in code so far.

- **Languages:** C# backend, TypeScript frontend.
- **Package boundaries:** Domain depends on nothing; Application depends on Domain; Infrastructure depends on Application and Domain; Api depends on Application and Infrastructure.
- **Money:** `decimal` in C#, `numeric(18,2)` in PostgreSQL, always positive; type gives direction. Never `float`/`double`.
- **IDs:** UUID/GUID primary keys, including Identity user IDs.
- **Ownership:** every financial record has a `UserId`, derived from the authenticated principal, never from the request payload.
- **Time:** timestamps persisted in UTC with a `...Utc` suffix (`CreatedAtUtc`, `UpdatedAtUtc`); transaction dates are date-only and must not shift.
- **Deletion:** archive accounts and categories that have history; do not cascade-delete financial history.
- **Balances:** computed from opening balance plus ledger movements (D006).
- **API:** controllers, not minimal APIs (D010); base route `/api/v1`; consistent status codes, validation responses, pagination, and error shapes.
- **Totals:** transfers, debt proceeds/repayments, and virtual savings allocations never count as income or expense in dashboards, budgets, or reports.
- **Configuration:** environment variables; `.env` files stay out of Git; commit `.env.example` with placeholders only. Local, preview, and production never share a database.
- **Migrations:** applied through a controlled step, tested locally first, not run automatically on every production startup.
- **Local ports:** API `http://localhost:5196` (launchSettings), frontend dev server `http://localhost:5173`.
- **Frontend tooling:** Tailwind CSS 4 through the `@tailwindcss/vite` plugin and `@import "tailwindcss"` in `src/index.css` (no `tailwind.config.js`); lint is `oxlint`.
- **Containers:** Podman locally; do not assume Docker Desktop.
- **Environment:** developer machine is a 2017 Intel MacBook Pro on macOS 13.7.8 (as reported in the spec; tool versions unverified — see `BLOCKERS.md` B002). Do not reinstall working tools without a demonstrated need.
