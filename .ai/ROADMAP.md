# ROADMAP.md — Sequential development plan

Milestones M0–M10 map one-to-one to Phases 0–10 of
`docs/raqam-project-specification.md` §11. Phase 11 (post-MVP improvements) is
out of scope and intentionally has no milestone; see `PROJECT.md`.

```text
[ ] Not started
[~] In progress
[x] Completed
```

A milestone is `[x]` only when its verification list was actually checked and
the evidence is recorded in `PROGRESS.md`.

MVP gate (spec §12): M0–M6, the report and transaction-export parts of M9, and
M10. M7, M8, and the PDF/XLSX and advanced-notification parts of M9 are approved
scope that may follow the first usable release if the user chooses to control
time; the default order below is the specification's order.

---

## [x] M0 — Repository and development environment

**Objective:** a clean, building skeleton in the specified structure.

**Deliverables:** inspection of the existing folder and any earlier
`ExpenseTracker` work; repository structure; `Raqam.sln` with the four projects
and correct references; React + TypeScript + Vite frontend with Tailwind CSS;
`.gitignore`; `.env.example`; basic README.

**Verification:** solution builds; API starts; frontend starts; no secrets
committed; repository structure understood.

**Manual actions:** user confirms tool versions on the Mac; user locates or
rules out the earlier `ExpenseTracker` directory; user creates the GitHub
repository when ready.

**Status note (session 2, 2026-11-10):** skeleton scaffolded; build, API start,
frontend start, and lint verified in the AI's Linux workspace (.NET SDK
10.0.114, Node 22.23.4). Not yet complete: the same checks on the developer's
Mac, `git init`, and the first commit. Stays `[~]` until the user confirms
those.

**Completed 2026-11-10 (session 3):** the user confirmed the checks on the Mac
were good and that the repository is pushed to GitHub. Completion rests on
that confirmation; the AI did not see the command output.

**M1 completed 2026-11-11 (session 4):** EF Core + Npgsql wired up, initial
migration applied, `/health` with a database check, global exception
handling, FluentValidation wiring (no validators yet), environment-based
console logging, OpenAPI document in Development, and an integration test
project — all verified by output the user shared, with one real mid-session
mistake (an AI edit briefly broke `Raqam.Infrastructure.csproj`; caught and
fixed the same session; see `.ai/PROGRESS.md`).

## [x] M1 — Architecture foundation

**Objective:** the API talks to PostgreSQL with production-shaped plumbing.

**Deliverables:** dependency injection; EF Core + Npgsql; environment-based
configuration; global exception handling; request validation; OpenAPI/Swagger
for development; `/health` endpoint; logging; initial migration.

**Verification:** API connects to local PostgreSQL; health endpoint responds;
migrations apply cleanly; a basic integration test passes.

**Manual actions:** local PostgreSQL (native or Podman) available with
credentials supplied by the user.

## [x] M2 — Authentication and security

**Objective:** secure single-user sign-in with 2FA and owner scoping.

**Deliverables:** ASP.NET Core Identity with UUID user IDs; login/logout; TOTP
2FA and recovery codes; authorization policies; cookie-vs-JWT decision; CORS and
CSRF strategy; rate limiting; owner-scoping infrastructure.

**Verification:** user can authenticate; 2FA works; protected endpoints reject
anonymous requests; ownership tests pass.

**Manual actions:** user enrolls an authenticator app and confirms TOTP and
recovery codes. Decisions needed: auth transport, public registration.

**Completed 2026-11-11 (session 5):** Identity with cookie auth (D016), no
public registration (D017), CSRF via a custom filter (D018), IP-keyed rate
limiting on login and 2FA (D019), and TOTP 2FA with recovery codes (D020) —
all built and verified by user-shared build/test output, including automated
tests for anonymous rejection, CSRF, rate limiting, and the full 2FA
enrollment/login flow. One verification item from the original list —
"ownership tests pass" — could not be run: there is no owner-scoped entity
yet to test against (`ICurrentUser`/`CurrentUser` are wired up and covered by
build/tests, but have nothing real to be exercised on until M3 creates the
first owned entity). That single item is carried forward as an M3 task
rather than treated as outstanding M2 work. README documentation (login,
CSRF, 2FA) added.

## [x] M3 — Core financial domain and database

**Objective:** a correct ledger.

**Deliverables:** Accounts; Categories and subcategories; Transactions; Income,
Expense, and Transfer domain rules; balance calculation; indexes, constraints,
and migrations; domain and integration tests.

**Verification:** accounts and categories can be managed; income, expenses, and
transfers work; balances reconcile; transfers are excluded from income/expense
totals.

**Completed 2026-11-11 (session 6).** Evidence (user-run, output shared):
`scripts/m3-smoke.sh` 56 passed, 0 failed over HTTPS; `dotnet test` green
(`Raqam.Api.Tests` 55 passed; the earlier 139-test run implies 84 in
`Raqam.Domain.Tests`, all passing); migration applied to the dev database and to
an empty scratch database; OpenAPI document lists every M3 endpoint. The M2
carry-over (cross-user ownership test) is covered by `OwnershipTests`. Details in
`PROGRESS.md`.

## [x] M4 — Core frontend

_Status 2026-11-20: all deliverables are written and the build, lint and test run passed on the user's machine; the browser walkthrough with the real API is still open (see `TASKS.md`, "M4 carry-over"). M5 was opened in parallel at the user's request._

**Objective:** core financial tasks usable in the browser.

**Deliverables:** application shell and navigation; sign-in and 2FA screens;
dashboard layout; account management; category management; transaction list,
filters, and forms; responsive layout; dark/light themes; loading, empty, and
error states.

**Verification:** user completes core financial tasks through the browser; UI
works at desktop and mobile widths; API validation errors are shown clearly.

**Manual actions:** user checks the UI on real devices if desired.

**Completed 2026-11-23 (session 8).** The user reported "yes all are fine" for the remaining browser checks (edit and delete, filter and
search, phone width, recovery-code sign-in, the no-negative-balance, no-future-date and this-month behaviour) and for lint and build.
The test runs are evidenced by output (251 backend, 354 frontend); the browser items by that report only.

## [x] M5 — Budgets and dashboard analytics

**Objective:** budgets and a dashboard whose numbers reconcile.

**Deliverables:** overall and category budgets; budget progress calculations;
threshold notifications; dashboard summaries; income/expense and category
charts; period filters and monthly comparisons.

**Verification:** budget calculations are accurate; dashboard totals reconcile
with transactions; transfers and debt/savings activity are correctly excluded.

_Status 2026-11-23: backend and frontend are written and all tests pass on the user's machine (251 backend, 354 frontend); the
user reports the budgets page and the dashboard work in the browser. Not closed until the hand check in `TASKS.md` Part 5 is
reported. Note on scope: alerts are shown as status on the budgets page and dashboard, with no stored notification inbox (D053)._

**Completed 2026-11-23 (session 8).** The user reported "yes all are fine" for the budget hand check and the dashboard-against-
transactions comparison. Evidence: 251 backend and 354 frontend tests passing (user output); the hand check rests on that report.


## [x] M6 — CSV import

**Objective:** safe statement import with preview and idempotent confirmation.

**Deliverables:** upload endpoint and UI; safe CSV parsing; column mapping;
preview/staging; validation and duplicate detection; user review and
confirmation; import history and summaries; idempotency and file limits.

**Verification:** a sample statement can be previewed and reviewed; invalid rows
are explained; duplicate rows are identified; confirmation creates only approved
transactions; retrying confirmation does not duplicate records.

**Manual actions:** user provides a representative (non-sensitive or sanitized)
sample bank CSV.

_Status 2026-11-23: opened in session 8. The user has no sample yet, so a made-up file is used (D056 to D060); the first real export may
need small mapping fixes. Parts 1 to 3 (reading the file, the import model, services and migration) are done; the API, screens and
verification remain (`TASKS.md`)._

_Status 2026-12-17 (session 10): API tests passed in session 9 (453 backend); frontend import screens and automated tests are written and passing, D061. The user subsequently confirmed the real-API sample walkthrough and asked to move on. M6 closed on 2026-12-17 (session 11), with independent full-browser accessibility/responsive checks carried forward as a follow-up; no separate audit was reported._

## [x] M7 — Recurring transactions

**Objective:** recurring items that generate exactly once.

**Deliverables:** recurrence model; due-transaction generation; monthly edge
cases defined; pause/resume/cancel; idempotency protection; upcoming list and
notification integration.

**Verification:** due transactions generate correctly; re-running the generator
does not duplicate occurrences; paused/cancelled schedules do not generate.

**Decisions accepted (D062–D064):** API worker and hosted trigger, clamp month-end while preserving the anchor, explicit missed-date review.

_Status 2026-12-17 (session 16): closed after user confirmed everything works in the real-API walkthrough. The standard backend suite passed 515/515 and frontend suite 389/389; independent browser visual/accessibility checks remain a follow-up and production scheduled wake/trigger verification is deferred to M10._

## [x] M8 — Savings goals and debts

**Objective:** goals and lent/borrowed tracking without double counting.

**Deliverables:** savings goals and contributions; lent/borrowed records;
repayments; linkage to actual account movements; outstanding-balance
calculations; relevant dashboard summaries.

**Verification:** goal and debt balances are accurate; no double counting
occurs; partial and full repayments work.

_Status 2026-12-17 (session 18): local 392/392 domain and 185/185 API tests passed (577 total). Dedicated savings/debt screens and dashboard integration implemented; build/lint passed, full frontend regression 407/407 and final focused planning suite 15/15 (four added after full-run discovery). User subsequently confirmed everything works; the M8 commit is present (0dfeab8). Closed 2026-12-27._

## [x] M9 — Reports, exports, and notifications

**Objective:** reports that reconcile, exports that are safe.

**Deliverables:** reports; CSV export; Excel export; PDF export; completed
in-app notifications; notification preferences; formula-injection protection
tests.

**Verification:** reports reconcile with source data; exports respect filters
and owner boundaries; notifications are deduplicated.

**Manual actions:** user confirmed QuestPDF Community License eligibility; restore and verify native rendering on Mac and Linux.

_Closed 2026-12-27: user confirmed everything works; 269/269 API tests and 446/446 frontend tests passed. CSV/XLSX/PDF exports, notification inbox/badge/preferences and deduplication complete. Linux PDF smoke test remains M10. The original scope is in-app notifications only; user asked about receiving alerts while portal closed, and a delivery preference/approval was requested._

## [~] M10 — Deployment and production hardening

**Objective:** native, same-origin HTTPS production app with verified restore, strictly zero cost and no payment card (D080).

**Deliverables:** native combined React/API publish on a verified no-card free .NET host; TLS PostgreSQL; protected durable keys, security headers and host policy; health checks and logs; production
migrations; backups; restore test; security and end-to-end tests; provider
pricing and free-tier review. Deployment checklist in spec §9.7.

**Verification:** production app accessible over HTTPS; authentication, 2FA, and
core flows work; database backup and restoration verified; no secrets exposed;
critical financial correctness tests pass.

**Manual actions:** nearly all of it — account creation, secrets, deploys,
backup configuration, restore test, pricing review. See `PROJECT.md` Manual
Action Rule.

---

## Current milestone

**M10 — Deployment and production hardening** (opened 2026-12-27).
M0–M9 accepted. User confirmed 287/287 API tests and real closed-tab Web Push
locally. D080: owner requires no Docker, no fees (including verification), no
card and no purchased domain. Native publish script, production secure
same-origin configuration and protected PostgreSQL key repository implemented;
new AddDataProtectionKeys migration scaffolded. Render free has no native .NET
and sleeps; MonsterASP.NET Free is a candidate with 30-minute idle timeout,
Neon Free is a database candidate; user confirmed both accounts created, actual Free plan/site/project still to be confirmed.
Backend/test projects build, frontend build/lint pass; user confirmed
309/309 API tests including security/certificate restart. Native portable
Release ZIP and idempotent PostgreSQL schema generated/verified offline.
Both shared runtimes now verified 10.0.16 locally (session 31).
User confirmed 701/701 backend tests and no known vulnerable packages from NuGet audit in all six projects. Next: frontend regression/local migration confirmation, owner confirms free plans/quotas, creates isolated website/project, enables free HTTPS, isolated native
startup, controlled migration and actual DB key persistence/restore. No continuous background delivery guarantee on
sleeping free plans. See TASKS.md and docs/deployment.md.
