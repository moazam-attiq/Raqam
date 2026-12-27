# PROGRESS.md — Session log

Reverse chronological. Record what actually happened; never rewrite earlier
entries.

## 2026-12-27 — Session 45: Web Deploy native argument quoting fix

Owner configured GitHub secrets, pushed a07d8cb, and manually triggered the
workflow. The supplied Windows deployment log confirms the build dependency
completed and MSDeploy was located; its command-line parser rejected the
PowerShell 7 escaped/outer-quoted destination argument before upload.
Set the PowerShell native argument preference to Legacy specifically for
MSDeploy and quote the source contentPath at property level. Preserved
TLS verification, manual migration gate and content-only deploy rules.
YAML/static checks passed; Windows runner/real Web Deploy cannot be tested
locally. Owner must push and start a new run (not rerun the old commit).
No application or database changes.

## 2026-12-27 — Session 44: Sticky header and manual releases (D082)

Sticky public header and anchor scroll offsets added; all 7 homepage tests
passed. Local browser validated scrolling and section links at 1440x900,
390x844 and 320x720 (header wraps on narrow mobile, headings visible).
Added manual GitHub Actions pipeline, release guide and root agent handoff;
updated native package verifier for the dashboard PWA start URL. Local native
Release ZIP built and verified; workflow YAML parsed and its manual trigger,
schema gate and build dependency checked. Frontend lint passed; full Vitest
run 452/456 under concurrent load, all four failing cases subsequently passed
on focused reruns (three together, remaining bulk-selection case in isolation).
Workflow limits frontend tests to two workers; a clean full CI run is still
required. Local .NET domain Release test assembly built, but VSTest aborted
on sandbox TCP listener permissions. No production migration, commit, push,
secrets setup or remote deployment performed. First owner-triggered run pending.

## 2026-12-27 — Session 43: Creator contact links confirmed

Owner confirmed Moazam Attiq, GitHub and exact Instagram, LinkedIn, Facebook,
WhatsApp, email, and portfolio links. All seven now appear in the creator
section; project repository remains a separate link. Added regression assertions
for exact destinations and safe external link behavior; 7/7 homepage tests pass,
production build completed (existing non-blocking chunk size advisory), clean lint.
No deployment; external destination availability not independently checked.

## 2026-12-27 — Session 42: Public project homepage (D081)

User requested public static project information, creator links and a dedicated
/dashboard route. Implemented an API-independent homepage with a clearly
fictional PKR ledger example, feature overview, workflow, security and architecture
details, and creator attribution. Confirmed name, GitHub, repository, LinkedIn and
professional email included; awaiting the exact public WhatsApp and optional
personal website URLs. Unknown links omitted, no private financial figures.
Moved dashboard from / to /dashboard, preserved auth guard/deep links and
sign-out behavior, updated navigation, sign-in default and return-home link,
PWA start_url (ID/scope unchanged) and public not-found route; updated docs.
Added public route/CTA/404 tests and query-preserving login regression; existing
dashboard tests use /dashboard. npm run build succeeded (non-blocking chunk size
warning), npm run lint clean, full frontend suite 456/456 in 33 files. Local Vite
listen and browser preview unavailable due permissions, so visual acceptance
remains owner-side; no backend changes/migrations, no commit/push/deployment.

## 2026-12-27 — Session 41: No-card scheduling feasibility research

User asked whether the hosted portal can remain alive around the clock
for free. Provider Free has 30 minute idle stop, AlwaysRunning and planned
tasks Premium-only; fair-use terms require shared resource limits. Neon
Free current 100 CU-hours/project/month, minimum default 0.25 CU, idle
scale-to-zero after five minutes. Keeping database active at minimum
0.25 CU for 24*30 hours uses ~180 CU-hours, so continuous worker polling
is not a viable guarantee. Candidate: Cloudflare Workers Free cron
trigger (advertises no card), call a narrowly authenticated actual
one-shot job (not public bypass/health pings) every 30–60 minutes if and
only if MonsterASP.NET confirms such external business-job scheduling
permitted on Free; avoid continuous hosted loops in that mode, preserve
idempotency/secure credentials, monitor Neon usage and no reliability
guarantee. Alternative: dedicated worker on already-running trusted
machine, or unverified separate free worker provider; needs uptime and
privacy/limit verification. No implementation, signup, scheduling or
deployment yet; owner approval/host confirmation required.

## 2026-12-27 — Session 40: Hosted smoke accepted; enable background workers

Owner confirms all requested Steps 1–4 done and working: debug/temporary
bootstrap removed, restart/login persistence, Neon row-count check, TOTP
and dummy financial flows including PDF/XLSX. Exact row counts and
individual outputs not shared, so aggregate owner acceptance only.
Owner requested hosted Web Push and recurring posting. Both workers already
published, no migration, ZIP or paid scheduler required. Verified config
keys, VAPID generator and option validation. Guide: generate one stable
distinct VAPID pair in owner private local file, copy values directly into
host private environment settings; set WebPush Enabled before WorkerEnabled,
enable recurrence separately, 60s initial test intervals. Device opt-in,
new unread budget-limit alert created after opt-in on another browser while
subscribed tab closed; no replay. Due-today dummy recurrence auto posts
once; pause test schedule. Free host idle 30 min, planned tasks premium,
Neon free compute/egress quotas; awake-time best effort only, no keepalive
or paid upgrades. Missed past occurrences require explicit Post/Skip
review, not automatic backfill. Owner changes/verification pending; no
hosted settings, secrets, migration or real-data operations by AI.

## 2026-12-27 — Session 39: First hosted launch accepted

User confirmed uploading Windows certificate fix and restarting.
https://raqam.runasp.net/health/live and /health both returned Healthy;
https://raqam.runasp.net/sign-in rendered login and user signed in
successfully. This verifies managed startup, certificate import and
startup-protected DB key ring, configured TLS connection and readiness
from owner evidence; not independent external verification. B007 initial
500.30 resolved. Owner next disables temporary ASP.NET Core debug logging,
sets SeedUser__BootstrapEnabled=false, removes seed email/password,
restarts while signed in and confirms session survives; check only key
and owner row counts in Neon (no XML or credentials). Enable 2FA, save
recovery codes offline, smoke dummy financial flows, test PDF/XLSX and
memory. Push/recurrence remain off until explicit awake-time policy and
host smoke; backup/restore on isolated database before using real data.
M10 remains open; no cloud edits or new charges by AI.
Local frontend full Vitest run: 447/448 passed, one long CSV import
scenario timed out at 5000ms (103.96s total). Exact failed case rerun
in isolation at unchanged timeout passed (6.50s process, 1 test). All
448 tests passed across the two runs, not one clean full run. No test
or application changes. Re-run full suite when convenient.

## 2026-12-27 — Session 38: Windows shared-host certificate import fix

Owner reported actual hosted failure CryptographicException HRESULT
0x80070002, 3419 decoded bytes; local PFX 3419 bytes, earlier saved Base64
and password comparisons matched. Provider documentation explicitly
recommends MachineKeySet | EphemeralKeySet for PFX imports on shared
Windows hosting without a loaded user profile (Free plan). Implemented
Windows-only combination, maintaining ephemeral semantics and encrypted
DB-backed key storage, other OS flags unchanged. Added platform flag
tests. API test build succeeded (0 errors/warnings), 32 isolated
security/model checks passed; restart with actual certificate deferred
because sandbox macOS keychain. Full native Release ZIP verified.
Generated `dist/raqam-windows-certificate-fix.zip` with only latest API
DLL; owner replaces DLL/restarts, preserves existing PFX, password,
variables and database. Actual hosted fix remains unconfirmed; if still
fails, check new log and provider's private-file PFX guidance without
exposing keys or paying for a user profile. No migrations/deployment
or secret handling performed by AI.

## 2026-12-27 — Session 37: Certificate-import diagnostics hotfix

User confirmed local PFX export password valid, repasted both values but
same startup error. Independently owner ran clipboard comparisons and
confirmed saved hosted Base64 MATCH and saved password PASSWORD_MATCH.
This rules out mismatch of saved values, but not platform delivery or
Windows import/key access. Improved sanitized KeyProtection diagnostics:
malformed Base64, PKCS12 import exception type/HRESULT/decoded byte count,
RSA key accessibility/strength and validity; no secret, raw native
exception or path printed. Added optional strictly consecutive numbered
Base64 parts as compatibility fallback only, not needed yet because
saved Base64 matches. Same private key and strict security requirements;
no schema/config/credential changes. Updated release verifier and added
owner clipboard helper for optional parts. Test build success (0 warnings,
0 errors); 29 offline security/model checks passed, actual certificate
restart cases still need user execution (sandbox macOS keychain limit).
Full native publish/ZIP integrity checks passed; 72 KiB
`dist/raqam-certificate-hotfix.zip` contains only updated Raqam.Api.dll
to avoid replacing private hosting configuration. Owner applies only hotfix,
captures fresh startup diagnostics with debug temporarily enabled. No
deployment, secret access or actual DB changes by AI.

## 2026-12-27 — Session 36: Hosted PFX certificate import failure

User supplied stdout exception from KeyProtection.Configure: "Data
Protection requires a usable, valid RSA certificate with its private key."
The application has reached managed startup and passed earlier runtime
and connection configuration parsing (not actual DB connectivity). This
error covers invalid/truncated Base64, wrong PFX export password, import
failure, absent RSA private key, insufficient RSA size or validity dates.
Owner should validate existing PFX locally using openssl without exposing
keys, then repaste Base64 (enter environment-variable name before copying
certificate value), use the verified export password without literal
quotes, restart and recheck. If still failing, compare saved Base64 exactly
and consider sanitized certificate-import diagnostics. Preserve same key
pair and DB key ring. No hosted or local secret inspected/changed.

## 2026-12-27 — Session 35: Generic CoreCLR startup event

User supplied IIS event "CLR worker thread exited prematurely" under site
root. This event alone does not identify cause. Verified Release DLL is
IL-only (no 32-bit-required or preferred flags), framework-dependent
in-process, shared runtime requirements both 10.0.16. Obtain actual stdout
exception from host ASP.NET Core debug tab; if empty, inspect adjacent
events and confirm 64-bit host/runtime with provider. Do not republish or
weaken production gates before diagnosis.

## 2026-12-27 — Session 34: Hosted startup error 500.30

User supplied screenshots showing IIS HTTP 500.30 for root, /health and
/health/live after attempting native deployment. This is a startup failure,
not an individual endpoint issue. Actual exception unknown; no evidence
to change code/config or weaken fail-closed settings yet. Reviewed startup
paths: runtime/host/origin, VerifyFull connection, PFX import, DB-backed
key initialization, owner seed/password and hosted dependency availability.
Official host diagnostic path: Websites → site → Logs → Event logs →
latest Application Error; if needed ASP.NET Core debug → Enabled →
Restart application & reload log. Disable immediately after capturing,
redact any credentials, keep Production and existing cert. No remote
configuration or DB changes made. Wait for sanitized startup exception.

## 2026-12-27 — Session 33: Hosted schema applied, deployment guidance

User reports both portals configured, all ten migrations done, public
site https://raqam.runasp.net/. Independently attempted HTTPS verification;
web retrieval unavailable and sandbox curl could not resolve host, so no
claim of successful HTTPS or runtime/startup. ZIP integrity and offline
package verifier passed again. Reviewed code: direct Npgsql endpoint and
VerifyFull TLS, exact HTTPS origin/AllowedHosts, x64 patched .NET host, stable
Raqam-Smoke app name and encrypted DB-backed Data Protection (PFX locally
generated by owner), one-time seed with 12+ character password, workers off
until acceptance. Guided private Scripting environment configuration, ZIP
upload/extract to host /wwwroot, liveness/readiness/login, remove bootstrap
credentials, restart/key-ring check, dummy data only. No provider changes,
secrets, real data, deployment or charges performed by AI.

## 2026-12-27 — Session 32: Backend regression/audit accepted; portal setup

User confirmed 701/701 backend solution tests passed, zero skipped or
failed; NuGet audit (direct and transitive, NuGet.org) reports no vulnerable
packages in all six projects. User confirmed both hosting accounts created.
No project/site, actual Free plan, hosted secrets or deployment yet
confirmed. Official portal docs verified: MonsterASP Free website creation
uses EU region, modern .NET scripting with x64 selected for native PDF,
support-activated free HTTPS after nonempty site content, private Scripting
environment variables, ZIP extraction to hosting /wwwroot (publish root).
Recommend truthful non-sensitive staging page and free HTTPS ticket before
app deployment. Create isolated Neon project in closest EU region, Postgres
only; use direct endpoint (session advisory locks) and VerifyFull TLS.
Owner applies existing idempotent SQL only to empty smoke DB, expects ten
migration history rows. User performs all cloud writes; no payment or
real financial data. Actual host runtime, memory, HTTPS, exports, keys,
backup/restore and final frontend regression remain pending.

## 2026-12-27 — Session 31: Patched shared runtimes confirmed

User installed Microsoft.NETCore.App and Microsoft.AspNetCore.App 10.0.16
side-by-side with 10.0.13. Verified directly on Mac; SDK 10.0.402 and local
EF tool 10.0.16. The standard EF schema command stalled in sandbox and was
cancelled; offline Release EF harness regenerated identical idempotent
SQL on actual patched runtime and package verification passed again.
No actual DB access, hosted changes or app startup. Next: local migration
confirmation, full regressions and dependency audit; owner-confirmed
zero-card free candidate signup and isolated test setup.

## 2026-12-27 — Session 30: Native release package and schema

User confirmed **309/309 API tests passed**, including the new production
security/certificate restart tests, no errors/skips. Shared runtime still
last verified at 10.0.13. Native Release publish from restored dependencies
succeeded: portable framework-dependent DLL, both shared runtimes require
10.0.16, workstation GC for constrained hosts, IIS web.config, Windows x64
QuestPDF native assets, compiled same-origin frontend and service worker.
Offline package verifier checked required files, runtime pin, defaults and
absence of development/known secret files. ZIP integrity passed; output
`dist/raqam-native.zip` (43 MiB) plus extracted folder. Frontend build had the
existing large chunk advisory. Added repeatable idempotent schema generator;
standard Release EF command was blocked by missing 10.0.16 runtime, so
generated `dist/raqam-release-schema.sql` (47 KiB) offline using the actual
Release migration assembly, and verified no pending model changes. No DB
connection, migration application or production startup. All dist artifacts
are ignored by git. Next: owner upgrades runtime and verifies fully free
candidate account/site/database signup; isolated native smoke, app settings,
controlled migration, bootstrap, restart/key persistence, export memory and
backup/restore. No deployment, account, payment or commit performed.

## 2026-12-27 — Session 29: Native production security (D080)

User requested no Docker, zero cost, no payment card even for verification.
Removed generated Docker files; native publish stages same-origin SPA/API.
Implemented TLS/host/runtime startup checks, secure cookies, trusted peer
forwarding, CSP/no-store and cross-site unsafe guard, public liveness, reduced
error secrets and explicit bootstrap. Added protected DB key ring and generated
AddDataProtectionKeys EF migration. Backend/test project builds succeeded
with zero warnings; frontend build and lint succeeded (existing chunk advisory).
Direct pure checks, HTTP security-header test and EF snapshot passed 21; certificate restart failed due to
sandbox macOS temporary keychain restriction; adjusted macOS PFX import flags,
user test required. No migration applied, publish/deploy or account created.
Research: free MonsterASP.NET native .NET/no card candidate but 30-minute idle;
Render no native .NET; Neon no-card free candidate. User must update runtime,
apply local migration, run full regression, native smoke, then approve verified
free signup and operational tradeoffs.

## 2026-12-27 — Session 28: Closed-portal push local acceptance

User confirmed the corrected API suite passed all 287 cases and a real Web
Push notification was received with the portal tab closed. Local migration,
package restore, VAPID configuration and opt-in delivery are accepted. Runtime
upgrade still outstanding (10.0.13 previously reported); production security,
hosting, persistent keys, container/PDF smoke test, backup/restore and
production delivery acceptance remain pending. Opt-out/sign-out and other
device/browser behavior not separately user-confirmed. Next: M10 Part 2.

## 2026-12-27 — Session 27: Web Push CSRF fixture correction

User reported 284/287 API tests passed: three push CSRF cases returned
415 Unsupported Media Type because the test posted a null body to JSON
endpoints. Separated the push cases and supplied valid synthetic subscription
JSON (including generated client keys for subscribe). Assert both HTTP 400
and the explicit CSRF rejection message; no production code/security policy
changed. Local focused verification required; sandbox MSBuild pipe denied.
User has restored the new NuGet package and still reports runtime 10.0.13.
Closed-portal live delivery acceptance and runtime patch remain pending.

## 2026-12-27 — Session 26: M10 Web Push extension

User approved Web Push; local runtime output remains .NET/ASP.NET 10.0.13.
Implemented subscription encryption/ownership, durable deliveries, bounded
retry, evaluator refactor, advisory lock, permission and device opt-out,
generic push worker/service worker, and manifest. EF scaffolded AddWebPush
using existing cached EF assemblies; offline snapshot comparison and generated VAPID key validation passed. Frontend production build/lint and
30 focused tests passed. New backend tests added, not executed against
actual package/runtime due to restore blocker. No real push, deployment,
migration application or commit. User must upgrade runtime, restore and test,
apply local migration, privately configure VAPID keys, and verify real-device
delivery; reliable hosting and persistent protected key ring pending.

## 2026-12-27 — Session 25: M9 accepted, M10 packaging/security opened

User confirmed all 446 frontend tests passed and everything works (prior
269/269 API pass). Closed M9 and archived its checklist. User asked whether
alerts arrive with portal closed; existing in-app notifications do not,
optional delivery scope/approval requested.

Part 1: aligned 10.0.16 Microsoft packages/EF tool + patched runtime image
for B005; non-root multi-stage API Dockerfile, restricted build context,
Render PORT binding, Vercel SPA rewrite and baseline headers; routine EF SQL
command logging disabled in Production and seed email omitted. JSON/XML
parse and diff checks passed. NuGet DNS failed and updated packages not
cached; installed runtimes 10.0.13, user must update and validate. Container
not built; no hosted accounts, migration, deployment or commit made.
Next: patched runtime/test validation then production domain/cookie, proxy/
key protection, hosting choices, backup and scheduler.

## 2026-12-27 — Session 24: M9 notification frontend

User confirmed full local API suite: 269/269 passed, no failures or skips,
10 build warnings, after the test-only CSRF fixture correction.
Implemented desktop/mobile notification bell and owner-scoped count,
paginated history with URL All/Unread filter and read-one/read-all, related
links, loading/error/empty states and manual refresh. Full-profile preference
form loads server defaults/existing settings, validates ranges and saves or
discards changes. Shell refreshes once on mount and on focus/reconnect, every
60s while visible, and after relevant successful financial changes/preferences.
No financial writes from notifications; mutations are not delayed by alert
generation. Mobile header wraps and menu closes on bell navigation.

Verification: initial focused 28/28 tests passed after fixing discard/reset;
final build and lint green, existing Vite large-bundle advisory. Full
regression 418/446 passed (28 failures, timed-out tests or DOM waits).
A single-worker rerun of failures hit more wait errors and was cancelled under
extreme host load (uptime 1-minute load average 128). Final notification suite
and budget-mutation assertion passed 12/12 with one worker and extended test-only
waits; no production behavior or existing assertions relaxed. Clean full
regression remains pending user-side. No commit or deployment.

**Next:** complete full regression, user live notification and XLSX/PDF
walkthrough, close M9, then M10.

## 2026-12-27 — Session 23: M9 CSRF test isolation

User ran the migrated API suite: 266/269 passed. The three failures
were HTTP 429 at login in CSRF test setup (notification read-all and two
logout cases), before the actual CSRF assertions. The new notification
CSRF cases took the class beyond the default per-IP five-logins/minute
limit on its shared TestServer. Changed CsrfTests to use the existing
ApiFactory (same test-only override as other login-heavy integration
fixtures); RateLimitingTests continues to use TestHostFactory and the
production default. No API policy, CSRF filter, database or app changes.

Verification: focused `dotnet test` compiled the API test assembly, then
VSTest aborted before execution because sandbox loopback socket bind is
not permitted. User-side verification required.

**Next:** rerun focused CSRF/rate-limit suite, then full API suite before
notification frontend. No commit made.

## 2026-12-27 — Session 22: M9 Part 3 notification backend

User ran local API suite: 238/238 passed, zero failures or skips. QuestPDF
restore and native integration tests succeeded. Build had ten warnings;
Excel/PDF live file inspection remains pending.

Implemented D077 persisted owner-scoped notifications and preferences,
explicit CSRF-protected refresh, Pakistan-calendar observed state, budget
warning and limit, recurring due soon, debt due/overdue, and savings
milestone/completion. Stable owner/event uniqueness prevents duplicates
under concurrent refreshes. Read history is idempotent and independent of
future preferences. Added API, authorization, CSRF and offline model tests.
EF design services scaffolded AddNotifications offline (two new tables only);
no database update performed. No UI or background scheduler added yet.

NuGet audit found existing ASP.NET Core Identity 10.0.14 moderate/high
severity advisories, recorded as B005 pre-production blocker. No advisory
suppression or unrelated dependency upgrade.

Verification: corrected ambiguous test validator calls; final API test
project build passed with 0 errors and 5 existing audit warnings. In-process
16 pure notification cases and EF migration/model match passed (17/17);
not a standard VSTest run or real database integration verification.

**Next:** user applies migration and runs API suite, then implement inbox,
badge and preferences UI. No commit made.

## 2026-12-27 — Session 21: M9 Part 1 accepted; Excel and PDF

User confirmed the reports/CSV walkthrough and asked to start Part 2.
Implemented dependency-free bounded Excel OOXML writer with typed dates
and money, exact-text fallback for large money, inline strings, formula
protection, freeze/filter headers, no external relationships. User explicitly
confirmed Community License review and eligibility; pinned QuestPDF
2026.9.2, added PDF writer with page numbers, repeating tables, A4/A3
landscape, 1,000-row cap, and bundled OFL-licensed Arabic/Urdu fallback.
Both formats use the same owner-scoped export data, with no schema change.
UI selects CSV/Excel/PDF across all four download locations; response MIME
checked and existing credentials/session/filters preserved.

Verification: 34 pure report/CSV/XLSX cases directly compiled with cached
references and invoked in-process. Independent ZIP and XML inspection
passed. This is not the full API suite. The earlier MSBuild command stalled
and was cancelled; QuestPDF is not in the cache and NuGet DNS is unavailable,
so the new full solution build/native PDF render was not executed here.
Frontend production build and lint passed (existing bundle-size advisory),
67 affected tests before PDF, final 21 export-focused tests after PDF.
Full frontend suite 431/433 passed (158.78s); two pre-existing import tests
timed out (5s, 15s). Unchanged imports file rerun in isolation: 10/10 passed
(15.06s). All 433 distinct frontend cases passed across runs. User needs local restore and API tests, then
real Excel/PDF walkthrough. D075/D076 document choices and limits.

**Next:** run `dotnet restore` then `dotnet test tests/Raqam.Api.Tests`
from backend, inspect all formats; persistent notifications after acceptance.
No commit made.

## 2026-12-27 — Session 20: M9 reports UI and CSV actions

User supplied standard local API run: 210/210 passed, no failures or skips
(392 domain tests passed in M8, not rerun in this session). Implemented
`/reports` and navigation, all six report types, date/account/category filters,
cash-flow grouping, separate monthly budget filters, ordinary net versus
separate other ledger movement, inline comparisons and client-side period
pagination. Shared CSV action on reports, filtered transactions, account
history and budgets; Blob download via the credentialed API client, no
pagination in export queries, 401/failed/non-CSV handling. All associated
ledger, budget, account and category mutations invalidate reports. D074
records page-local filters and no new dependencies.

Production build and lint passed (existing Vite large-chunk advisory).
46/46 focused and dashboard/routing regression cases pass. First complete
frontend run: 422/423 passed; one existing Budgets test timed out waiting
for its level-three headings. The test now explicitly waits for the loaded
category name with scoped timeout, retaining all assertions. Budgets and
Reports rerun: 40/40 passed. Final full rerun: **423/423 passed** across
30 files (105.41 seconds).

**Next:** live reports and CSV walkthrough with user data, then XLSX/PDF
(QuestPDF licensing decision) and persistent notifications. No migration
or commit in this session.

## 2026-12-27 — Session 19: M8 accepted; M9 report and CSV backend

M8 accepted by user ("yeah everything works"), committed as 0dfeab8.
Archived checklist, opened M9 and recorded D072–D073. Implemented
authenticated bounded ledger reports with ordinary totals/net, separate debt
and transfer classifications, calendar buckets, category/account breakdown,
and existing monthly budget math. Shared transaction search/filter/sort
query for bounded CSV data, account-filter signed movement, report export
using the same service, no-store download response, safe UTF-8 CSV renderer
with formula-injection protection and typed money. No migrations, package
installs or frontend edits. Build 0 warnings/errors, 16 pure cases passed
in direct invocation; standard VSTest aborted because socket bind denied.
Five real database/API integration and four auth cases compile but are not
executed. User runs updated API suite locally; reports/downloading UI,
XLSX/PDF (license decision) and persistent notifications remain.

## 2026-12-17 — Session 18: M8 backend verified and frontend implemented

User pasted standard local runs: 392/392 Domain and 185/185 API tests passed
(577 backend cases). The API tests exercise the M8 schema. Implemented
savings goals list/detail/create/edit/archive, date and amount inputs,
contribution/reversal history and progress; debt list/detail/create/metadata
edit, status/direction filters, due/overdue attention and repayment history,
partial/full repayment with outstanding limit. Added app navigation, route
links from ledger entries, dashboard cards for goal progress and separate
owed-to-you/you-owe totals. Virtual allocations never write account balances.
Protected financial forms preview cash direction, reuse frozen request
payload/UUID on uncertain response, and require review after version
conflicts. Cache invalidation covers affected balance/ledger/report queries
after debt writes but is savings-only after goal changes. Request identity
is scoped to the open form, not persisted across a reload (D071).

Verification: frontend production build and lint passed, existing Vite
large-bundle size warning remains. Full regression 407/407 (28 files) passed;
four more M8 cases were added after discovery and the final focused run
passed 15/15 (2 files), giving 411 distinct cases verified across those
runs. Full final 411 suite and real-API browser walkthrough are user-side
follow-up. No new backend migration needed. M8 is [~] pending user acceptance;
then M9 reports, exports and notifications.

## 2026-12-17 — Session 17: M8 application, persistence, API and ledger compatibility

User confirmed all 391 standard domain tests passed. Implemented owner-scoped
savings CRUD/archive/history and debt create/read/metadata edit/repayment
services and routes; virtual savings never touch the ledger. Debt principal
and repayments save atomically with protected ledger entries. Exact history
retries return existing entries; immutable creation metadata fingerprint
allows equal debt-create retries after edits. Account xmin and aggregate
revisions protect concurrent writes. Balance debt in/out totals and all
report/import exclusions updated. Additive migration
`20261217131215_AddSavingsGoalsAndDebts` generated offline; no live DB changes.
Downgrade refuses to discard existing financial history. Test cleanup order
updated for new foreign keys and real API/database regressions added
(including ownership, CSRF/auth, budget/monthly exclusion, concurrency and
unique ledger links). Existing frontend history shows debt types/signs,
filters and balance breakdown, disallowing independent mutations.

Verification: both backend test projects compile with zero warnings/errors;
392/392 domain cases and two EF model/tracking checks pass in direct
in-process invocation, not VSTest. Frontend production build and lint pass
(the existing large-chunk warning remains), 394/394 tests pass. The actual
PostgreSQL migration, full standard backend suite and browser walkthrough
remain user-side. Next from `backend`: `dotnet ef database update --project src/Raqam.Infrastructure --startup-project src/Raqam.Api`, then
`dotnet test tests/Raqam.Domain.Tests` and `dotnet test tests/Raqam.Api.Tests`.
Dedicated M8 savings/debt screens and dashboard follow a green database suite.

## 2026-12-17 — Session 16: M7 accepted, M8 domain

User confirmed M7 real-API walkthrough ("yeah everything works move on to M8").
M7 closed against previous 515 backend and 389 frontend passing tests plus
user acceptance. Archived checklist to TASKS-M7.md. The independent browser
axe/colour-contrast/responsive audit remains a follow-up; M10 production
scheduler trigger not configured. Opened M8 based on spec §§3.9–3.10/6.4,
recorded implementation choices D068–D070.

Built virtual SavingsGoal/SavingsContribution aggregate: target/metadata,
immutable positive append-only allocation/reversal events with one full
reversal, derived completion/remaining balance, archive retains read-only
history, request guard, no account movement. Built Debt/DebtRepayment aggregate:
lent/borrowed, immutable principal facts, mutable descriptive metadata,
partial/full/overpayment validation, derived outstanding/due/overdue/settled.
Both principal and repayment return matching protected Transaction entries
(DebtLent, DebtBorrowed, DebtRepaymentReceived, DebtRepaymentPaid) with debt and
optional repayment IDs, signed effect, no ordinary category, and no ordinary
transaction creation/edit or import/recurrence attachment. History mutations
increment aggregate revision for future xmin guards. No API/persistence
integration yet. Explicitly ignored debt-source columns in EF mapping until
Part 2 can add debt FKs, correct SQL aggregation, type constraint/column width
and migration together; existing DB mapping remains compatible. Do not enable
debt postings until all ledger consumers, generic delete guard and idempotency
are integrated.

Added **43 new domain test cases**. Domain-test and API-test projects built
with **0 warnings/errors** using cached dependencies. Standard filtered
VSTest again aborted at loopback bind (SocketException 13). Temporary
reflection harness invoked the test methods, inline and member data directly:
all 43 new cases and all **391 domain cases passed**, zero failures. The
initial harness needed correction for old null/byte theory data; final run
passed. This is not an official test-runner or real-DB run. No migration,
dependency, commit or deployment.

**Next:** user runs `dotnet test tests/Raqam.Domain.Tests` from backend
(expected 391). Then Part 2 application/persistence: atomic debt-linked
ledger posting, balance/reporting/CSV exclusion, request identity, versioning,
constraints, migration and API. M8 remains [~].

## 2026-12-17 — Session 15: M7 backend verified; recurring frontend/dashboard

The user supplied the full standard backend run: **515 passed, 0 failed/skipped**,
duration 55.7 s, build succeeded (60 s). This verifies the scheduler and blocked
status tests from session 14. Implemented recurring route/sidebar, list and
status filtering, versioned create/edit with active references and PKT default,
pause/resume/cancel confirmations, oldest-date generate/skip confirmations,
blocked reason, last posted/skipped dates, dashboard card/attention link and
Recurring badge on generated ledger rows. Captured date/version protect action
intent even if the worker advances the schedule while confirmation is open;
edit conflicts offer load-latest. DateField supports optional draft tracking
and distinct calendar labels so invalid date text cannot silently reuse an
old value. The signed-in shell polls every 30 seconds while visible and
refocuses; newly observed generated dates refresh actual ledger-dependent
queries. Account/category/ledger/import changes also invalidate eligibility.
Recorded D067. No backend, migration or package changes.

Verification: first 18 targeted recurrence tests passed. The four-worker full
test run had 384 passes and two existing import-test timeouts (5 s and 15 s)
under concurrent load. Added three more recurrence tests, improved invalidation
and date accessibility; final `npm run lint`, `npm run build` passed (existing
Vite large-chunk advisory). Final `npm test -- --maxWorkers=2`: **389/389 tests
passed in 27 files** (including the previously timed-out import tests).
The recurring feature tests cover 21 cases and the App route test is extended.
Real browser layout/contrast/axe checks and actual API UI walkthrough remain
unverified; normal frontend DOM tests use mocked HTTP. Previous sandbox
loopback restriction prevents independently hosting/connecting the app.

**Next:** user runs HTTPS API and web dev server; verifies creation, one
automatic posting with no duplicate, overdue generate/skip, pause/resume/cancel,
and dashboard/ledger in the browser. Keep M7 open until acceptance; production
wake trigger configuration and reliability verification remain M10.
No commit or deployment.

## 2026-12-17 — Session 14: M7 persistence verified; automatic worker

User supplied the full standard backend test output: **509 passed, zero failed
or skipped**, test duration 59.6 s, build succeeded. That verifies the previous
recurrence persistence/generation integration work. Implemented the scheduled
background service and scoped sweep runner: startup sweep, 60-second default
interval after completion, PKT due-today selection, separate scopes per
candidate, cancellation, scan retries and item failure isolation. The existing
generation/idempotency/ledger checks remain authoritative. Added current
owner-scoped blocked eligibility to GET recurring list/detail for active due
or missed schedules without changing schema. Mutation responses use the saved
schedule rather than extra eligibility reads after commit. Development launch
profiles opt in; integration-test hosts explicitly force the worker off. D066
records production opt-in and permitted scheduled wake/check via the existing
health endpoint; no external provider configured or tested.

Updated backend and API-test project build succeeds with **0 warnings/errors**.
Added five worker orchestration tests and one archived-account integration test,
plus blocked-reason assertions on existing integration tests. Standard filtered
VSTest aborted at the sandbox loopback bind (SocketException 13); a temporary
in-process reflection harness directly invoked the five worker tests:
**5 passed, 0 failed**. This does not exercise the real database/host or substitute
for the standard full suite. No new migration, dependency, commit or deployment.

**Next:** stop any separately running dev API, run `dotnet test` from backend,
and share the result. Part 4 recurring screens/dashboard follow passing
verification. Production scheduled wake configuration and reliability checks
remain M10; M7 is still [~].

## 2026-12-17 — Session 13: M7 domain verified; persistence and generation API

User ran the standard domain tests locally and pasted the result: **345 passed,
0 failed/skipped**. That verifies the session 12 calendar/domain work. Implemented
the owner-scoped recurring application service, request validation, PKT clock,
internal automatic generator and exact-date explicit review (generate/skip).
The generator reuses normal transaction domain rules and BalanceGuard, saves
the transaction and schedule watermark atomically, and protects replay using
the schedule xmin and unique occurrence identity. Lifecycle commands are
version-checked. Ordinary ledger entries now report their nullable immutable
recurrence source. No automatic worker has been registered yet.

Added EF configuration/repository/DI and the authenticated recurring-transactions
controller. Generated `20261217122232_AddRecurringTransactions` and its designer
and snapshot offline using the already-installed EF 10.0.14 tool. Host discovery
in the sandbox stalled, so a temporary design-time factory pointing at a dummy
local database was built solely for metadata scaffolding and then removed; no
database connection, migration application, or real transaction occurred.
Inspected Up/Down: additive nullable source columns, schedule table with owner
FKs/date constraints, unique partial occurrence index and Restrict source FK.

Authored three domain transaction-source tests, integration tests for CRUD,
ownership, pause/resume/cancel, due-today internal generation, missed-date review,
future/archived references, insufficient balance, replay/deletion, concurrent
approval and unique-index enforcement, plus a PKT clock boundary test.
Updated test cleanup to remove schedules after transactions. API and both test
projects compile locally (0 warnings/errors; sequential builds with
`--no-restore --disable-build-servers -m:1 -p:UseSharedCompilation=false`).
VSTest/real PostgreSQL execution remains a user action in the sandboxed setup;
these newly authored tests have not yet been executed. Updated architecture and
D065, checklists and README.

**Next:** user runs the local migration update and full `dotnet test`; following
passing output, implement the scoped timer worker and external-trigger wiring
plan, then recurring frontend/dashboard. M7 remains [~]. No commit/deployment.

## 2026-12-17 — Session 12: M7 decisions and recurrence domain

The user approved the recommended scheduler, month-end and explicit missed-date
review policies (“yeah go with your recommendations and start implementation”).
Recorded D062–D064. Added `Raqam.Domain/RecurringTransactions/` frequency/status
enums, calendar arithmetic and the recurrence template. Monthly recurrence keeps
its original day, dates use inclusive end, and a monotonic resolved-date watermark
prevents replay; pause/resume preserves outstanding dates for review, cancel is
terminal, and unsupported transfers, bad amounts and foreign/archived or wrong
category references are rejected. Editing applies to unresolved dates only.

Added `RecurrenceCalendarTests` and `RecurringTransactionTests` (40 new cases).
`dotnet test tests/Raqam.Domain.Tests --no-restore --disable-build-servers
-p:UseSharedCompilation=false` compiled both projects, then VSTest aborted
because its loopback listener bind is denied by the sandbox. Invoked the newly
compiled test methods and their inline theory cases in a temporary in-process
reflection harness: **40 passed, zero failed**. This is not a full VSTest run;
no test harness files were added to the repository. The user must run the normal
domain suite on the Mac.

**Next:** application/infra model and transaction-generation persistence with
owner scoping, unique occurrence identity and atomic ledger+watermark save;
then API, worker and UI. No migration, ledger entry, live scheduler or frontend
recurrence changes were made in this step. M7 remains [~].

## 2026-12-17 — Session 11: M6 accepted, M7 opened

The user confirmed the real-API sample CSV walkthrough and requested moving on
(“yeah done move on”). M6 is closed based on that report and the previous passing
453 backend and 367 frontend tests; no independent full-browser axe/contrast or
responsive result was provided, so those checks remain a follow-up. Archived the
M6 checklist and opened M7 in ROADMAP/TASKS. Asked the user to choose the scheduler,
month-end and missed-occurrence policies before coding the recurrence feature.
No implementation, commit or deployment in this step.

## 2026-12-17 — Session 10: M6 import frontend

Resumed from the existing dirty working tree at M6 Part 5; no earlier files
were reverted. Added `features/imports/` (API hooks/contracts, upload and history,
mapping form, paginated review with per-row inclusion/categories and page-scoped
bulk actions, confirmation and cancellation, closed-batch summary). Registered
the two import routes and the sidebar item. Shared API client now sends multipart
FormData and PATCH using the existing CSRF token/retry. Confirmation refreshes
all ledger-dependent query caches. No package or migration changes. D061 records
the frontend decisions.

Verification: frontend build and lint pass (existing Vite >500 kB bundle warning).
All 364 tests passed on the first full run. Added three more cases (upload limit,
page-scoped bulk selection and route registration); targeted tests passed. A subsequent full run had 366 passing tests and one timeout in the 51-row pagination test under concurrent load. The test was made less expensive and given a scoped timeout. Final full run: `npm test -- --maxWorkers=4` passed all 367 tests in 26 files. A
temporary axe-core semantic check scoped to the four new main-content views in
jsdom passed without violations (colour contrast disabled, no layout engine).
The local sandbox refused a loopback listener (EPERM); an isolated headless
Chrome debugging pipe also timed out. Full-browser axe, colour contrast and
responsive layout remain unverified. Backend was not changed or rerun; the last
user-shared backend result was 453 passing tests in session 9.

Updated README, architecture and milestone notes. Added a real-API walkthrough
with expected sample counts and balances to TASKS.md. M6 stays [~]; no commit
or deployment performed.

**Next:** check browser accessibility and responsiveness, then import the made-up
statements with a disposable local account and report the results. Only then
close M6 and discuss M7 scheduling decisions.

## 2026-11-30 — Session 9: M6 import API, sample files and API tests

Written: `Api/Controllers/ImportsController.cs` (`api/v1/imports`), `docs/samples/signed-amounts.csv` and `debit-credit.csv` (made-up),
`Raqam.Api.Tests/ImportTests.cs`, and in `TestApiClient.cs` a multipart upload helper plus cleanup of the three import tables.

**Verification:** the AI's workspace cannot reach NuGet (B004), so the user ran `dotnet test` on the Mac and shared the output: build
succeeded, 453 of 453 tests passed, none skipped. Part 4 is complete.

**Next:** Part 5 (import screens). M6 stays `[~]`.

## 2026-11-23 — Session 8 (continued): M6 import model and services

Written and checked by the user's runs: the import model in Domain (`ImportMapping`, `SavedMapping`, `ImportRowEvaluator`,
`ImportFingerprint`, `ImportRow`, `ImportBatch`); `dotnet test tests/Raqam.Domain.Tests` 299 of 299 passed (user output).

Then Application and Infrastructure: `ImportService` (confirm creates every transaction through `Transaction.Create` in one save, checks the
balance once for the batch, and is repeatable), `IImportRepository`/`ImportRepository`, three new tables (`ImportBatches`, `ImportRows`,
`AccountImportMappings`), `Transaction.ImportBatchId`, DI registrations. The user reported "everything is successful" for build, domain
tests, the `AddImports` migration (applied) and the existing API tests; no output was pasted, so this is user-reported. The migration
files are on disk. The service itself has no tests yet.

One refinement to D057: in the debit/credit layout a `0.00` in the column that does not apply counts as empty (banks print it); two
non-zero amounts, or two zeros, are still an invalid row.

The user stopped here and will continue in a new chat. M6 stays `[~]`.

**Next:** Part 4 in `TASKS.md`: `ImportsController`, the made-up sample statements, API tests. Then the screens (Part 5), then Part 6.

## 2026-11-23 — Session 8 (continued): M4 and M5 closed, M6 opened, CSV reading core

The user answered "yes all are fine" to the list of remaining checks (M5 hand check, dashboard against transactions, M4 browser items,
lint and build). M4 and M5 are closed in `ROADMAP.md` on that report plus the test output already shared (251 backend, 354 frontend);
no figures were pasted for the browser items. The M5 checklist is archived as `TASKS-M5.md` and `TASKS.md` is now the M6 checklist.

M6 design, with the user's answers: no sample file yet (a made-up one is used); the column mapping is remembered per account;
categories are picked in the review screen with bulk apply; the overdraft rule (D049) is checked once for the final balance of the
whole batch at confirm. Recorded as D056–D060, including two choices of mine: a hand-written CSV reader instead of CsvHelper (no new
package; reversible) and a two-step API (upload, then apply mapping) instead of the spec's single preview call.

Written (Domain, `Imports/`): `CsvReader` (UTF-8 and size/row/column/cell limits, zip/PDF/xls refusal by content, quotes, delimiter
detection), `DateFormats` (9 exact layouts, ambiguity reported), `AmountParser` (thousands marks, currency marks, minus or brackets, never
rounds). 3 test files. The user ran `dotnet test tests/Raqam.Domain.Tests`: 205 of 205 passed, first time.

**Next:** the import model (`ImportMapping`, `ImportRowEvaluator`, `ImportBatch`, `ImportRow`), then services, migration `AddImports`, API,
screens. README and `docs/architecture.md` get their M6 sections at close-out.

## 2026-11-23 — Session 8: Dashboard analytics (M5 Part 4), test results, Part 5 documents

Resumed M5 at Part 4. The user left the chart approach to the AI, so D055 chose hand-built HTML/CSS charts and no new dependency;
income and expense are blue and orange because green and red failed the colour-blind check in dark mode.

Written: `features/dashboard/` gained `dashboard-api.ts`, `dashboard-period.ts` (period in the address), `dashboard-display.ts`
(change figures, category rows, axis), `PeriodFilter`, `SummaryCards`, `CategorySpendingCard`, `MonthlyChartCard` (with a table
view), `BudgetOverviewCard`; `DashboardPage` composes them above the balances and recent transactions. `budget-display.ts` now holds
the status colours the budgets page kept locally, transaction changes also refresh the dashboard queries, and `index.css` has the
two chart colours. Tests: +49, 354 in all. In the AI's workspace: tsc, lint, build and tests clean; axe-core clean in light and
dark at 390, 768 and 1280 px, tooltips, table view and custom range included; no overflow or console errors (stubbed API).

User results shared the same day: `npm test` 25 files, 354 tests passed. First `dotnet test`: 251 tests, 250 passed, 1 failed,
`A_bad_period_is_refused` for `to=2010-01-02`, which is 3654 days apart and so valid; my test was wrong, not the validator. The case
became `to=2010-01-08`. Second run: 251 of 251 passed. The user then reported that everything works in the browser (no specific
figures). `npm run lint` and `npm run build` were not run by the user.

Part 5 documents: README (budgets and dashboard, pages), `docs/architecture.md` (budgets and dashboard section, frontend bullets),
D055 in `DECISIONS.md`, `ROADMAP.md` and `CONTEXT.md` brought up to date. M5 stays `[~]` and M4 stays `[~]`: the budget hand
check and the dashboard-against-transactions comparison are not reported, and M4's edit/delete, filter/search, phone-width and
recovery-code checks are still open.

Process incident: a doc push of `TASKS.md` and `PROGRESS.md` delivered a stale copy (the first version of a file written twice under
the same name), which reverted the earlier update; it was only noticed when the next staging showed the original sizes. Both were
rebuilt in full. Pushes are now written under a new name and read back from the device before they are reported.

**Next:** the user does the 5-minute hand check in `TASKS.md` Part 5 and reports it; then M5 can close. After that M6 (CSV import)
needs a sample bank CSV from the user and its open decisions made with them.

## 2026-11-20 — Session 7 (continued): User confirmations

User reported (no output pasted): 2FA works with a real authenticator app; the budgets page works in the browser. Recorded in
`TASKS.md`. Correction: the user also said `dotnet test` passed, but the next output they shared was a
compile error in `DashboardTests.cs`; the fix was committed twice (the first did not land on the device,
caught by reading the file back). The backend test run is therefore unverified. M4 stays `[~]`: edit/delete, filter/search, phone-width and recovery-code checks are not yet
reported. The user is committing M4 fixes, M5 Parts 1–3 on a branch to merge into main.

## 2026-11-20 — Session 7 (continued): Budgets page written

User ran `dotnet test` on the dashboard backend, which first failed to compile on a missing `using` in
`DashboardTests.cs` (my omission, fixed); no passing output pasted yet.

M5 Part 3 written: `features/budgets/` (API hooks, `BudgetsPage`, `BudgetFormDialog`, month helpers),
`/budgets` route and a sidebar link, and the transaction mutations now also refresh budget queries.
Checked in the AI's workspace only: 305 frontend tests, lint and build clean, axe clean in light and
dark for the list, both dialogs and the delete confirmation, no overflow at 390 and 768 px. The month
is in the address (`?month=2026-11`); alerts are computed from the server's status (D053), with no
notification inbox. Needs the user: `npm test`, `npm run lint`, `npm run build`, and a look in the
browser.

**Next:** Part 4, the dashboard analytics (period filter, income/expense/net with change, category and
monthly charts, budget alerts).

## 2026-11-20 — Session 7 (continued): Budgets confirmed, dashboard backend written

User reported the budgets migration applied and "everything working" after one test compile error
(my mistake: `SqlStateAsync` and `WithDbAsync` are on `TestDatabase`, not `TestApiClient`; fixed). No
test output was pasted after the fix, so M5 Part 1 is recorded as user-reported.

M5 Part 2 written, not compiled: `GET /dashboard/summary` (period, previous period of equal length,
expense by top-level category) and `GET /dashboard/monthly` (N calendar months, zero-filled), service,
validators, controller, a monthly-totals aggregate on `ITransactionRepository`, and `DashboardTests`
(previous-period window edges, subcategory rollup, transfers excluded, archived category, other users,
agreement with the transaction list, validation, year boundary). Decision D054. No migration.
Needs the user: `dotnet test`.

**Next:** Part 3, the Budgets page (frontend).

## 2026-11-20 — Session 7 (continued): M5 opened, budgets backend written

User said the rest is being tested on their side and to move to the next phase. Done first:
README and `docs/architecture.md` now describe the frontend, the no-overdraft rule (D049) and the
no-future-date rule (D051); `npm install` is needed for `uqr`. M4 stays `[~]` (browser
walkthrough open); M5 is `[~]`. `TASKS.md` is now the M5 checklist; the M4 one is kept as
`TASKS-M4.md` with the open items listed.

M5 Part 1 (budgets backend) written, not compiled: `Budget`, `BudgetProgress` (80% and 100%),
service, repository, controller, an expense-by-category aggregate, the entity configuration with
a `NULLS NOT DISTINCT` unique index and check constraints, and tests (domain, API, database
constraints). Decisions in D053, including a scope reduction: alerts are shown as status, with
no stored notification inbox. Needs the user: `dotnet ef migrations add AddBudgets`, `dotnet ef
database update`, `dotnet test` (commands in `TASKS.md`). The test client's cleanup now deletes
budgets before categories, so run the migration before any test run.

**Next:** user runs the migration and `dotnet test`; then Part 2 (dashboard summary and monthly
endpoints) and the frontend parts.

## 2026-11-20 — Session 7 (continued): Test results, no future dates, 2FA screen

User ran `dotnet test` and `npm test`, `npm run lint`, `npm run build` and shared the output: backend
159 of 159 passed (this includes the D049 no-overdraft tests), frontend 19 files / 246 tests
passed, lint 0 and 0, build OK.

Then asked for 2FA to be in scope and for future-dated transactions to be blocked, and said to
move on while they test.
- **Future dates (D051).** Server rule in `Transaction.Apply` (UTC today + 1 day), form limit and
  message, 3 domain tests, 3 API tests (`FutureDateTests`), 2 frontend tests. Backend not run yet.
- **2FA screen (D052).** `/security` page: turn on with QR and key, code check, recovery codes
  shown once, turn off with confirmation; `uqr` added for the QR. 10 tests; axe clean; QR decoded
  back to the exact link in a real browser. Frontend: 259 tests in the AI's workspace.

**Next:** user runs `npm install` (new dependency), `dotnet test`, `npm test`, and tries 2FA with
a real authenticator app, then signs out and in with a code and with a recovery code.

## 2026-11-20 — Session 7 (continued): Part 8 walkthrough feedback, no-overdraft, month filter

User ran `npm install`, build, lint and test and shared the output: install up to date, build OK
(chunk over 500 kB warning only), lint 0 warnings and 0 errors, vitest 18 files / 219 tests all
passed. Walkthrough, as the user reported it: sign-in works but 2FA was never enabled or
exercised (there is no 2FA setup screen, deferred in D043); creating accounts and categories
works; income, expense and transfer work. Edit, delete, filter and search, a visible API
validation error and phone width were not reported.

New requirements from the user, done:
- **No negative balances (D049).** Backend `BalanceGuard`, opening balance >= 0, new
  `OverdraftTests`, and updated existing tests that relied on overdraft. Frontend: account form
  rejects a negative opening balance; transaction form shows the available balance and blocks a
  larger expense or transfer. **Backend is not compiled or run yet.**
- **Month filter and date limits (D050).** Default 1st of this month to today; From/To cannot be
  in the future; today is highlighted more.
Frontend: 246 tests pass in the AI's workspace; tsc, lint and build clean.

**Next:** user runs `dotnet test` and `npm test` and shares the output; decide on the 2FA screen,
on blocking future-dated transactions, and on when to do debts (M8) relative to M5.

## 2026-11-20 — Session 7 (continued): Part 7 quality pass

User said to continue. Built the app and ran axe-core in headless Chromium against stubbed API
responses: every page and dialog in light and dark, then every page in its loading, empty and
server-error state, then widths 390 / 768 / 1024 / 1440, theme persistence across a reload,
and keyboard use. Found and fixed six things (D048): focus was lost to the page top when a
dialog closed; at tablet width the transactions table hid Amount and the row buttons; a hidden
table header made the page scroll sideways; sign-in's brand panel was outside a landmark;
loading placeholders were not announced; the account page had no title when it failed.
After the fixes axe reports nothing in any of those runs. Added 4 tests (focus restore: opened
by a button, by a confirm, mounted open with an autofocus field, opener removed; plus a heading
assertion).
219 tests pass in the AI's scratch workspace; tsc, lint and build are clean. Not run on the
user's machine, no real API call from the UI yet, and no screen reader was used.

**Next:** Part 8 needs the user: `npm install`, then `npm run build && npm run lint && npm test`
and `npm run dev` with the API running, sign in, and go through the walkthrough in TASKS.
Their output is what ticks Parts 2 to 7 and lets M4 close.

## 2026-11-20 — Session 7 (continued): Part 6 written, dashboard layout

User said to continue. Checked the backend first: there is no totals or reports endpoint, and
the checklist says layout only, so the dashboard uses what exists: account balances and the
transaction list. Written: total balance card, accounts list, the latest 8 transactions, a
quick "New transaction" button, and a section-by-section loading, empty and error state. The
total is summed in whole paise and left out (with a note) if any balance failed to load,
rather than showing a partial figure. Two helpers were shared with the transactions page
(row text, signed amount). Recorded as D047.
215 tests pass in the AI's scratch workspace (11 new); tsc, lint and build are clean;
screenshots in light, dark and phone width reviewed. Not run on the user's machine, and no
real API call from the UI yet.

**Next:** the user runs `npm test` and `npm run dev` and looks at the dashboard with real data.
Then Part 7 (quality pass: loading/empty/error states, responsive and accessibility checks,
theme persistence) and Part 8 (verification and close-out), which need the user's real output.

## 2026-11-20 — Session 7 (continued): Part 5 written, transactions screens

User said to move on. Read the real controller, validators, service, domain rules and the
repository's search before writing, so the form follows the API: income and expense need a
matching category, a transfer needs two different accounts and no category, a new transaction
may not use an archived account or category but an existing one may keep it, and the list
filters are from, to, type, account, category, search, sort and page.

Written: transactions list with filters, sort and paging kept in the address; create and edit
dialog with type-dependent fields, "Save and add another", last-used account remembered, and
`400` and `409` handling; delete with confirmation; helpers for filter parsing and category
options; tests. Screenshots showed the phone layout hiding the row buttons and filling the
screen with filters, so the mobile columns were reworked and the filters fold behind a button;
table cells now use less side padding on small screens (also affects the accounts tables).
204 tests pass in the AI's scratch workspace (42 new this part); tsc, lint and build are clean;
screenshots in light, dark and phone width reviewed. Not run on the user's machine, and no
real API call from the UI yet. Recorded as D046.

**Next:** the user runs `npm test` and `npm run dev` and records a few real transactions
(an expense, an income, a transfer), then checks the account balances; then Part 6 (dashboard).

## 2026-11-20 — Session 7 (continued): Part 4 written, categories screens; accounts 409 fix

User said to move on. Read the real category contracts, validators, service, domain rules and
the exception handler before writing. Found that the API answers a duplicate name with 409,
the same status as a stale version, with no code to tell them apart, and that account names
are unique too. That showed a bug in the Part 3 accounts dialog: a duplicate name on an edit
would have offered "Load latest", which replaces what was typed, and its test had used an
invented 400. Both fixed with one shared check (refetch and compare the version), recorded
in D045 as a correction to D044.

Written: categories tree with an Expenses/Income switch, create and edit dialog (colour
swatches, parent choice, subcategory with fixed parent), archive confirmation that warns
about subcategories, the tree helper, and tests. 162 tests pass in the AI's scratch workspace
(23 new, plus 2 changed in accounts); tsc, lint and build are clean; screenshots in light,
dark and phone width reviewed. Not run on the user's machine, and no real API call from the
UI yet.

**Next:** the user runs `npm test` and `npm run dev` and tries accounts and categories against
the real API; then Part 5 (transactions).

## 2026-11-20 — Session 7 (continued): Part 3 written, accounts screens

User said to move on after the navbar and toast change. Read the real account contracts
(controller, request and response records, validators, service, balance, the 409 body)
before writing the screens. Written: accounts list with balances, create and edit dialog
with 409 "Load latest" recovery, archive with confirmation, account detail with balance
breakdown and paged history, plus shared `Select` and `Pagination` and the transaction
types. Recorded as D044. 139 tests pass in the AI's scratch workspace (19 new); tsc, lint
and build are clean; screenshots of list, detail, form in light, dark and phone width were
reviewed, which found and fixed clipped columns on a phone. Not run on the user's machine
yet, and no real API call has been made from the UI.

**Next:** the user runs `npm install`, `npm test` and `npm run dev` and looks at the
accounts pages against the real API; then Part 4 (categories).

## 2026-11-20 — Session 7 (continued): navbar and dynaura toasts

User asked for toasts from `dynaura` and the theme toggle in a navbar (laptop and mobile).
Checked that `dynaura` exists on npm (Dynamic Island style toasts, React supported, zero
dependencies) and read its documentation before using it. `ToastProvider` now mounts its
`Toaster` and `notify` calls `dynaura.success`, `.error` or `.info`; theme colours are CSS
variables. The shell gained a top navbar (theme toggle, email, Sign out); the sidebar is
navigation only; the mobile top bar carries the toggle. Recorded as D042 amendment 2.
Scratch checks pass again (120 tests, lint, build); screenshots reviewed. Not yet run on the
user's machine.

## 2026-11-20 — Session 7 (continued): Part 2 written, authentication screens

**Read first:** the real auth controllers and contracts. Sign-in answers 200 with
`succeeded`, `requiresTwoFactor` and `lockedOut` even for a wrong password; the 2FA routes
are `verify` and `recovery-code`. Recorded in D043.

**Written (frontend/raqam-web/src):** `features/auth/` (`auth-api`, `session`, `RequireAuth`,
`AuthLayout`, `SignInPage` with password, authenticator-code and recovery-code steps),
global 401 handling in `lib/query-client.ts`, routes in `App.tsx`, sign-out and the signed-in
email in the shell, test helpers `test/api-mock.ts` and `test/render-app.tsx`, and 19 new tests
(guard, sign-in outcomes, 2FA, sign-out, 401). `App.test.tsx` now signs a user in first.

**Checked in the AI's scratch workspace:** typecheck, lint, build, and 120 tests (in three
timezones). Screenshots reviewed for sign-in (light, dark, mobile), the code step and the
signed-in shell. Not yet run on the user's machine, and never against the real API.

**Deferred:** the 2FA setup and disable screen (D043).

**Not done:** the user's `npm test`, and a real sign-in with `npm run dev` and the API on
the https profile.

**Next:** user verifies sign-in for real; then Part 3 (accounts).

## 2026-11-20 — Session 7: Part 1 verified; brand pass written (D042)

**Verified by the user:** `npm run build`, `npm run lint` and `npm test` all passed on
their machine after the Radix install. Part 1 items ticked in `TASKS.md`.

**Design request:** the user did not like the look and asked for brand consistency and
better light and dark modes. Recorded as D042: lapis and gold palette as CSS variables with
semantic Tailwind names (no `dark:` variants in components), a lapis sidebar in both themes
with a gold current-page marker, IBM Plex Sans with tabular figures, the Arabic wordmark
رقم in Reem Kufi, flat outlined cards, shadows only on overlays, a new favicon.

**What changed (frontend/raqam-web):** `src/index.css` (tokens, fonts, focus ring, `num`
utility), `src/components/layout/` (new `Wordmark`, `AppShell`, `PageHeader`,
`NotFoundPage`), `ThemeToggle`, and the UI kit (`Button`, `Input`, `Card`, `Badge`, `Table`,
`Spinner`, `EmptyState`, `ErrorState`, `FormField`, `Dialog`, `ConfirmDialog`,
`DateField`, `ToastProvider`), `public/favicon.svg`, `package.json` (two font packages).

**Checked in the AI's scratch workspace:** typecheck, lint, production build and all 101
tests pass; screenshots reviewed in light, dark, mobile, dialog and calendar states. All
text pairs meet 4.5:1. Not yet run on the user's machine.

**Icons (same session):** the user asked for icons on buttons. Added `lucide-react`; nav
items, menu button, theme toggle, calendar, toast dismiss and Try again now have icons, and a
new `IconButton` is ready for row actions. Scratch checks pass again (101 tests, build, lint).

**Not done:** the user's `npm install`, `npm test` and a browser look at the new design;
Parts 2-8.

**Next:** adjust the design if the user wants changes, then Part 2 (sign-in, 2FA, guard).

## 2026-11-11 — Session 6 (continued): M4 Part 1 foundation written

**What was written (frontend/raqam-web):** Vite proxy and Vitest config, `@` alias,
`.env.example` → `/api/v1`, theme bootstrap in `index.html`; `src/lib` (API client with
lazy CSRF and one retry, `ApiError` mapping, PKR money helpers, dayjs date helpers per
D041, theme, query client); UI kit in `src/components/ui` (Radix dialog, alert dialog,
popover; date field with typed input and calendar); theme provider and toggle; app shell
with sidebar, mobile menu and skip link; placeholder pages; routes. 49 files, with tests.

**Verification so far:** pushed through the bridge and re-read back, 49/49 byte-identical.
In the AI's own scratch workspace: typecheck, lint, production build and 101 Vitest tests
passed (also under 5 timezones). Not yet run on the user's machine.

**Found:** the real recovery-code route is `/two-factor/recovery-code`; the README had
`redeem-recovery-code`. Fixed. README "Run the frontend" now covers the https profile,
proxy, `.env.local` and test scripts.

**Not done:** user's `npm run build`, `npm run lint`, `npm test` output; a browser check
of the shell, theme and proxy/cookie flow; Parts 2–8.

**Next:** user installs the Radix packages (done per the user) and runs the checks; then
Part 2 (sign-in, 2FA, guard).

## 2026-11-11 — Session 6 (continued): date format decision (D041)

The user answered the D040 check-in with one change: use dayjs, and show dates as
`18 May 2026` everywhere. Recorded as D041 (appended, D040 left as written). Reading
taken: display format only; the API and URL parameters keep `YYYY-MM-DD`. Because the
native date input cannot show that format, date fields become a button with a calendar
popover (`react-day-picker`); flagged to the user as an added dependency. D040 is
otherwise treated as accepted. `TASKS.md` Part 0 and Part 1 updated; the install
command gained `dayjs` and `react-day-picker`.

**Not done:** still no frontend code; dependencies not yet installed.

## 2026-11-11 — Session 6 (continued): M4 opened

**Discussed with the user (recommended option unless noted):** dev API access through
the Vite proxy (D037); Radix UI primitives + Tailwind for components (D038, the user
chose this over the recommended hand-built set); Vitest + Testing Library in M4 (D039).
The AI also set frontend conventions (D040: feature folders, TanStack Query, RHF + Zod,
money as strings, dates as `YYYY-MM-DD`, theme via system/toggle, confirmed destructive
actions, dashboard layout only) and asked the user to confirm or change them.

**What was written:** D037–D040 in `DECISIONS.md`; `TASKS.md` replaced with the M4
checklist (Parts 0–8); `ROADMAP.md` M4 `[~]`; `CONTEXT.md` state line.

**Found while reading:** the README says the recovery-code route is
`/two-factor/redeem-recovery-code`, but the OpenAPI document lists
`POST /api/v1/auth/two-factor/recovery-code`. One is wrong; added to Part 2 to confirm
against the controller and fix. The frontend `.env.example` still points at
`http://localhost:5196/api/v1`; it changes with Part 1 (D037).

**Not done:** no frontend code yet; dependencies not installed.

**Next:** the user confirms D040 (or changes it); then Part 1 — the user installs the
dependencies and the AI writes the proxy config, API client, helpers, theme, shell and
base components.

## 2026-11-11 — Session 6 (continued): M3 closed

**Verification (user-run, output shared):** `dotnet test` on `Raqam.Api.Tests`: 55
passed, 0 failed ("Test Run Successful"); with the earlier 139-test run (117 passed
+ 22 rate-limit failures, now fixed) that puts `Raqam.Domain.Tests` at 84 passing.
`/openapi/v1.json` lists every M3 endpoint (accounts incl. `/transactions` and
`/balance`, categories, transactions) alongside auth and 2FA. Earlier in the session:
`scripts/m3-smoke.sh` 56 passed, 0 failed over HTTPS; migration applied to dev and to
an empty scratch database.

**What was written:** Part 6 ticked with test names against each exit criterion;
Part 4 OpenAPI item and Part 3 multi-record item ticked (the only multi-record change
is the parent-category archive, one `SaveChangesAsync`); README (status, test
projects, HTTPS profile, accounts / categories / transactions section with a curl
walkthrough and rules); `docs/architecture.md` (all four projects, M3 cross-cutting
pieces); `CONTEXT.md` state refreshed (it still described session 2); `BLOCKERS.md`
known bugs line; `ROADMAP.md` M3 `[x]` with evidence and current-milestone text.

**Not done / caveats:** the README curl walkthrough is written from the contracts and
the verified smoke script but was not run line by line. The `dotnet test` counts for
the Domain project are derived, not read from output. The M4 checklist is not drafted;
M4 is not opened. Optional: `DROP DATABASE raqam_scratch;` as `postgres` (not reported
back).

**Next:** discuss M4 (core frontend) decisions with the user, record them, then replace
`TASKS.md` with the M4 checklist.

## 2026-11-11 — Session 6 (continued): Part 5 tests green

**What happened:** user created `Raqam.Domain.Tests` and ran `dotnet test`: 117 passed,
22 failed. Every failure was `429 Too Many Requests` in `InitializeAsync`: xUnit creates
a new class instance per test, so each test signed in again and passed the login limit
(5 a minute, D019). My earlier assumption that `InitializeAsync` ran once per class was
wrong. Fix: `Program.cs` reads `RateLimiting:LoginPermitLimit` (default 5, so production
is unchanged); `ApiFactory` (in `TestApiClient.cs`) sets it to 100000 and is the fixture
for `OwnershipTests`, `BalanceTests`, `RulesAndConcurrencyTests` and
`DatabaseConstraintTests`; `RateLimitingTests` still uses the default factory. All six
files pushed and verified with `cmp`.

**Verification:** user re-ran `dotnet test` and reported "success" (green; counts not
shared). Part 5 ticked on that basis, and the Part 3 ownership item (covered by
`OwnershipTests`).

**Not done:** OpenAPI review (Part 4); Part 3 item on multi-record changes in one
transaction (parent-category archive cascades to children; not yet confirmed);
Part 6 walkthrough; Part 7 docs and closing M3.

**Next:** Part 6 (map the exit criteria to the smoke test and tests by name, review
`/openapi/v1.json`), then Part 7.

## 2026-11-11 — Session 6 (continued): Part 5 tests written (unbuilt)

**What was written:**
- `Raqam.Domain.Tests` (new project, files only): `MoneyRulesTests`, `AccountTests`,
  `CategoryTests`, `TransactionTests`. Every transaction rule has a passing and a failing
  case: the three shapes, matching category type, destination rules, same-account
  transfer, amount (zero, negative, 3 decimals, beyond `numeric(18,2)`, boundaries),
  same-owner "not found" messages, archived references (new vs already attached), update
  incl. type change and a failed update leaving the entity unchanged, text limits, and
  `SignedEffectOn` for income, expense and both ends of a transfer.
- `Raqam.Api.Tests`: `TestApiClient` (throwaway signed-in user with cookie and CSRF
  token, typed helpers, cleanup in FK-safe order, `SqlStateAsync`); `OwnershipTests`
  (Alice and Bob: 404 for every operation on accounts, categories and transactions,
  cross-user references in transactions rejected, lists and filters never leak, a
  payload `userId` is ignored and the stored owner is the caller);
  `BalanceTests` (SQL balance equals `Σ SignedEffectOn` for 3 accounts across 12
  transactions at 6 `asOf` dates incl. components and the transfers-net-to-zero
  invariant; ledger totals exclude transfers; edit/type-change/move/delete update the
  balance; archived account keeps history); `RulesAndConcurrencyTests` (401 when
  anonymous, stale-version 409 for accounts, transactions and categories, duplicate
  names 409, invalid amounts and 11 rule violations 400, 404 for missing references,
  subcategory rules and archive cascade, literal `%` and `_` search, parent-category
  filter includes children, type/date/sort/paging, invalid list queries 400);
  `DatabaseConstraintTests` (check constraints for amount, type and shape; same-owner
  foreign keys for account, category and parent; Restrict on delete; unique names for
  accounts and categories incl. NULLS NOT DISTINCT; `xmin` changes on update).

**Verification:** none yet; the AI workspace cannot compile or run tests.

**Not done:** creating the `Raqam.Domain.Tests` project and building; the run; OpenAPI
review; Part 6 (exit-criteria walkthrough) and Part 7 (docs).

**Next:** user creates the project (commands in TASKS Part 5), runs `dotnet build` and
`dotnet test`, shares output; fix any failures; tick Part 5.

## 2026-11-11 — Session 6 (continued): smoke test 56/56; Part 4 verified

**What changed:** after restarting the API with the explicit `ILIKE` escape, the user
re-ran `scripts/m3-smoke.sh`: **56 passed, 0 failed** (reported as a count; the full
output was not shared). That includes the literal-`%` search, description and
merchant search, and the categories section (create, duplicate 409, subcategory
rules, stale-version 409, archive cascade). Part 4 controller items and the
`api/v1` / CSRF / 409 item are ticked. The exact cause of the earlier empty `%` search
was never isolated; the explicit escape character fixed it.

**Not done:** OpenAPI document review; Part 5 tests (domain unit tests, DB
constraint tests, cross-user ownership, SQL balance vs `SignedEffectOn`, ledger
totals excluding transfers); Part 6/7.

**Next:** Part 5.

## 2026-11-11 — Session 6 (continued): first smoke run 43/44; search escape fixed

**What happened:** the user ran `scripts/m3-smoke.sh` against the running API:
**43 passed, 1 failed**. Passing: login and CSRF flow, 401 when anonymous, account
create / duplicate 409 / validation 400, stale-version 409 on accounts and
transactions, income / expense / transfer creation, every rule rejection, 404 for
unknown ids, balances (Cash 1149.50, Bank 6700, `asOf` 849.50 and 7000, and after
edit and delete 1100 and 1300), history, type / date / account filters, sort,
paging, bad page size and date range, archive behaviour.

**Failure:** `search=%` (a literal percent sign, scoped to the Cash account) returned
0 rows; the expense has the merchant "Cafe 50%", so 1 was expected. Cause not
confirmed. Likely suspect: the implicit `ILIKE` escape. Change: `TransactionRepository`
now passes the escape character explicitly (`ILike(..., pattern, "\\")`, i.e.
`ESCAPE '\'`). The script also got two checks that tell the cases apart
(`search=lunch` for description, `search=CAFE` for merchant and case-insensitivity),
and a categories section: create, duplicate 409, subcategory under a parent, wrong
type 400, a third level 400, stale-version 409, and archive cascade.

**Verification:** the 43 passes are user output. The fix and the new checks are
pushed, **not run**.

**Not done:** the re-run; OpenAPI review; Part 5 tests.

**Next:** user restarts the API and re-runs the script; if the `%` check still fails
the new description / merchant lines show whether search itself or the escape is at
fault.

## 2026-11-11 — Session 6 (continued): controllers build; smoke script written

**What changed:** the user reported the build with the three controllers as
successful (no output shared). Wrote `scripts/m3-smoke.sh`: it logs in as the seeded
user over HTTPS (the cookies are `Secure`, so `https://localhost:7271` with
`curl -k`), fetches the CSRF token again after login, then checks ~50 things:
401 when anonymous; seeded categories; create/duplicate/validation on accounts;
409 on a stale account and transaction version; income, expense and transfer
creation; the type rules (zero and 3-decimal amounts, wrong category type,
transfer to the same account, transfer with a category, unknown account/transaction
-> 400/404); balances including `asOf`; account history, filters, a literal-`%`
search, sort and paging; edit, delete and the balance following them; archive.
It leaves two archived accounts in the dev database per run (accounts are never
deleted, D029).

**Verification:** syntax-checked with `bash -n` only; **not run**. Part 4 items stay
unticked until the user runs it and shares the output.

**Not done:** the smoke run; OpenAPI review; cross-user (404) check, which needs a
second user and belongs in the Part 5 tests; totals-excluding-transfers check
(no endpoint yet, M5), also Part 5.

**Next:** user starts the API with `--launch-profile https` and runs the script;
then Part 5 tests.

## 2026-11-11 — Session 6 (continued): slice 2 built; Part 4 controllers written

**What changed:** the user reported `dotnet build` and `dotnet test` as "success"
for slice 2 (no counts shared), so Part 3 compiles and is wired. Ticked the
Part 3 items that are about code existing (contracts, validators, use cases,
balance, totals); the ownership and rule behaviour still needs Part 5 tests.
The fresh-database migration check was also finished (see below).

Wrote Part 4: `AccountsController` (list, create, get, update, archive,
`/transactions` history, `/balance?asOf=`), `CategoriesController` (list with
`includeArchived` and `type`, create, get, update, archive) and
`TransactionsController` (list with filters, create, get, update, delete), all
under `api/v1`, thin wrappers over the services. Auth comes from the existing
fallback policy and CSRF from the global filter.

**Verification:** Part 3 build user-reported. Controllers are pushed but
**unbuilt**; no HTTP call has been made yet.

**Not done:** build of the controllers; OpenAPI review; tests (Part 5); curl
walkthrough (Part 6).

**Next:** user builds, then runs a first curl smoke test (login, CSRF token,
create account, create transaction, balance); then Part 5 tests.

## 2026-11-11 — Session 6 (continued): slice 1 built; Part 3 slice 2 written

**What changed:** the user reported the `dotnet add` FluentValidation, build and
test commands as successful (no counts shared), so slice 1 is built. The
fresh-scratch-database migration check failed for environment reasons, not code:
`raqam_dev` cannot create databases (`permission denied to create database`), and
the connection string used the literal placeholder `<your dev password>`
(`28P01`). Re-run with the admin role `postgres` creating the database
`OWNER raqam_dev`: `dotnet ef database update` then applied `InitialCreate`,
`AddIdentity` and `AddCoreFinancialDomain` to the empty database and printed
`Done.` (user output; the one `fail` line is EF's expected first query for the
not-yet-existing `__EFMigrationsHistory` table). Rule 16 is therefore met. The
`\dt` listing and the drop were not reported back.

Wrote slice 2: transaction contracts, validators (new `PositiveAmount` rule),
`ITransactionRepository`, `TransactionService` (list with filters, sort and
paging; account history; get; create; update with version; hard delete),
`LedgerService` (account balance with optional `asOf`; income/expense totals
excluding transfers), and `TransactionRepository` (owner-scoped; balance and
totals are one aggregate query each). Registered in `Program.cs` and
`DependencyInjection.cs`. Recorded D036.

**Verification:** slice 1 user-confirmed. Slice 2 is pushed but **unbuilt**; the AI
workspace cannot compile.

**Not done:** build of slice 2; controllers (Part 4); tests (Part 5), including
the check that the SQL balance agrees with `Transaction.SignedEffectOn`.

**Next:** user runs `dotnet build Raqam.sln` and `dotnet test`; then Part 4
controllers.

## 2026-11-11 — Session 6 (continued): Part 2 verified; Part 3 slice 1 written

**What changed:** the user re-ran the build and `dotnet test` (7/7 passing,
user-reported) and the `psql` check: 10 Expense and 5 Income categories, and
`SELECT xmin FROM "Accounts"` ran without error (0 rows, no accounts yet). Part 2
is therefore verified, except the fresh-database migration check (rule 16),
which stays open. Recorded D033 (composite-key same-owner enforcement), D034
(advisory lock for seeding), D035 (Application layer structure).

Started Part 3 with accounts and categories: `NotFoundException`,
`ConflictException`, `IUnitOfWork`, `MoneyValidation`; per feature the request
and response records, FluentValidation validators, a repository interface and a
service; Infrastructure repositories and `UnitOfWork` (translates concurrency
and unique-index failures to 409); registration in `Program.cs` and
`DependencyInjection.cs`; string enums in JSON; 404 and 409 mapping in
`GlobalExceptionHandler`.

**Verification:** Part 2 items are user-confirmed via shared output. Part 3
files are pushed but **unbuilt**; the AI workspace cannot compile.

**Not done:** adding the `FluentValidation` package to `Raqam.Application`
(user command); building; transaction use cases, balance, ledger totals;
controllers (Part 4); tests (Part 5).

**Next:** user adds the package and builds; then Part 3 slice 2 (transactions).

## 2026-11-11 — Session 6 (continued): first test run found a seeder race; fixed

**What happened:** the user applied the migration (the seeder queried the new
tables without error, so it applied) and ran `dotnet test`: 4 of 7 passed, 3
(`CsrfTests`, `TwoFactorTests`, `AuthorizationTests`) failed at host startup with
`40P01: deadlock detected` inside `DatabaseSeeder.SeedDefaultCategoriesAsync`.
Cause: xUnit starts several `WebApplicationFactory` hosts in parallel, each runs
the seeder, and they all inserted the default categories at once. The earlier
`catch (DbUpdateException)` did not help because the non-retrying Npgsql
execution strategy wraps the failure in an `InvalidOperationException`. This was
the race the AI had anticipated but guarded against too narrowly.

**Fix:** category seeding now takes a PostgreSQL advisory lock
(`pg_advisory_lock`) on a connection held open for the check-then-insert, and
releases it afterwards, so only one host seeds and the rest see the categories.
The catch block was removed. Pushed and read back identical (first push did not
land; second did).

**Verification:** the failure and the 4 passing tests are from the user's shared
test output. The fix is not yet built or tested.

**Next:** user rebuilds and re-runs `dotnet test` and the `psql` category check;
then D033 and Part 3.

## 2026-11-11 — Session 6 (continued): migration created and reviewed; seeder written

**What changed:** the user built and ran `dotnet ef migrations add
AddCoreFinancialDomain` (reported success; output not shared). The AI read the
generated migration: tables Accounts, Categories, Transactions with the planned
check constraints, `(UserId, Id)` unique keys, composite foreign keys (all
`Restrict`), unique name indexes, and the owner-scoped indexes. Nothing
unexpected; `xmin` is the row-version marker only. Default category list
confirmed (spec §3.4 examples; the user said "you decide"). `DatabaseSeeder`
now also creates default categories for the configured seed user when that user
has none (D021); it is restricted to that one user so test throwaway users never
get categories (their deletion would fail on the `Restrict` foreign keys).

**Mistake and correction:** the first push of `DatabaseSeeder.cs` left the Mac
with a half-edited copy (it called `SeedDefaultCategoriesAsync`, which was not in
the file) — a different silent-push failure from the usual "old content stays".
Found by comparing byte counts and content on read-back, re-pushed, and
verified identical. Never built in that state.

**Verification:** migration file read and reviewed by the AI; seeder verified
identical on the Mac after the re-push. **Not built** (seeder), **not applied**
(migration), no tests run.

**Not done:** apply the migration to `raqam_dev`; confirm `xmin` works and no
extra column exists; build and start the API to see the seeder create
categories; apply to a fresh database (rule 16); record the composite-key
decision (D033); Parts 3–7.

**Next:** user runs the apply and build commands in the session reply and shares
output; then Part 3 (Application layer).

## 2026-11-11 — Session 6 (continued): Part 1 built; Part 2 EF configuration written

**What changed:** the user ran `dotnet build` and reported success, so the Part 1
domain code compiles (build output itself not shared). Part 1 checkboxes ticked.
Started Part 2: `AccountConfiguration`, `CategoryConfiguration`,
`TransactionConfiguration` (tables, string enums, `numeric(18,2)`, `xmin`
concurrency via `IsRowVersion()`, check constraints for positive amounts, valid
types, and transfer/non-transfer shape; unique account name per owner; unique
category name per owner + parent + type with NULLS NOT DISTINCT; `(UserId,
TransactionDate)` index; all foreign keys `Restrict`) and three `DbSet`s on
`RaqamDbContext`. Same-owner enforcement is a database rule: composite
`(UserId, Id)` alternate keys on Accounts and Categories, referenced by
composite foreign keys from Transactions and from subcategory to parent.

**Verification:** the Part 1 build is user-confirmed. The Part 2 files are
unbuilt and have no migration; the AI cannot compile or run EF here.

**Not done:** build of Part 2; migration `AddCoreFinancialDomain` (created and
reviewed before applying); seeder (waiting on the default category list);
everything in Parts 3–7. Test cleanup note for Part 5: foreign keys to the user
are `Restrict`, so tests that create a throwaway user and data must delete the
data before the user.

**Next:** user builds, creates the migration, shares the output; the AI reviews
the generated migration (no stray `Version` column, constraints present) before
it is applied.

## 2026-11-11 — Session 6 (continued): M3 Part 1 domain code written, unbuilt

**What changed:** wrote the domain layer in `Raqam.Domain`: `Common/`
(`DomainException`, `MoneyRules`, `Guard`), `Accounts/` (`Account`,
`AccountType`), `Categories/` (`Category`, `CategoryType`), `Transactions/`
(`Transaction`, `TransactionType`). Rules enforced in the entities: positive
amounts with at most 2 decimals (D030); income/expense need a category of the
matching type; transfers need a distinct destination and no category; owner
checks on every referenced account and category (cross-user ids give the same
"not found" message as a missing one); newly referenced archived accounts or
categories are rejected (D024); one-level subcategories of the same type
(D028). `GlobalExceptionHandler` now maps `DomainException` to a 400
ProblemDetails. The choices that go beyond the spec are listed in `TASKS.md`
Part 1.

**Verification:** all ten files were pushed to the Mac and read back identical
to what was written. **Not built, not tested**: the AI workspace has no .NET SDK
and cannot reach the installer, so the code has never been compiled.

**Not done:** `dotnet build` on the Mac; Part 1 checkboxes stay unchecked until
it passes; domain unit tests (Part 5); everything in Parts 2–7.

**Next:** user runs `dotnet build backend/Raqam.sln` and shares the output; fix
any compile errors; then Part 2 (EF configuration, migration, seeder).

## 2026-11-11 — Session 6 (continued): remaining M3 Part 0 defaults confirmed

**What changed:** the user confirmed all eight proposed defaults unchanged.
Recorded as D025 (repository-style persistence interfaces), D026 (explicit
owner filters, 404 for others' resources), D027 (`xmin` concurrency, 409 on
stale `PUT`), D028 (one-level subcategories), D029 (transactions hard-deleted;
accounts/categories archived only), D030 (reject extra decimals), D031
(editable opening balance, PKR fixed), D032 (`asOf` balance). `TASKS.md` Part 0
is fully checked; `ROADMAP.md` current-milestone note updated.

**Verification:** documentation only; no code, build, or test.

**Next:** start `TASKS.md` Part 1 (domain entities and rules), then Part 2
(EF configuration and migration), with the user running `dotnet` commands.

## 2026-11-11 — Session 6: M3 opened; Part 0 decisions made, checklist written

**Context:** M2 closed at the end of session 5 with one verification item
(cross-user-id ownership test) carried forward because no owner-scoped entity
existed yet. This session opened M3.

**What changed:**

- Read `ROADMAP.md`, `PROGRESS.md`, `TASKS.md`, `DECISIONS.md`, `BLOCKERS.md`,
  `CONTEXT.md`, `docs/architecture.md`, and spec §3.2–§3.4, §4, §6.2–§6.4,
  §7.3–§7.5, §8.2, §10, §11 Phase 3, §16.
- Discussed four open M3 decisions with the user; all four were answered with
  the recommended option and recorded: D021 (default categories are per-user
  owned rows), D022 (transaction date is a plain date), D023 (transfers are one
  row created through `/transactions`), D024 (negative balances allowed;
  archived accounts/categories reject new activity).
- `TASKS.md` replaced with the M3 checklist (Parts 0–7), including the
  carried-over ownership test. Eight further defaults (persistence access
  pattern, owner-scoping style, `xmin` concurrency, one-level subcategories,
  hard-delete of transactions, decimal-place handling, editable opening balance,
  `asOf` on balance) are listed as **proposed, not yet confirmed**, and are not
  recorded as decisions.
- `ROADMAP.md`: M3 marked `[~]`; "Current milestone" note updated.

**Verification:**

- Nothing in the application changed; no build or test was run. The AI had no
  shell on the Mac this session, so `git status` / `git log` were not checked
  and the repository was not compared with what `.ai/` describes beyond the
  files read.
- Not verified: that the pushed `.ai/` files landed on disk (to be re-staged
  and read back after the push).

**Not done:** confirmation of the proposed defaults; any M3 code.

**Next:** the user confirms or changes the proposed defaults in `TASKS.md`
Part 0; record them as D025+; then start Part 1 (domain entities and rules)
and Part 2 (EF configuration and migration), with the user running `dotnet`
commands.

## 2026-11-11 — Session 5: Identity auth verified; owner-scoping, CSRF, rate limiting, and TOTP 2FA built

**Context:** Continuing M2. Previous session left `AuthController`
(login/logout/me) and the authorization fallback policy written but not yet
run.

**What changed:**

- `AddIdentity` migration created and applied; `AspNetUsers`/`AspNetRoles`/
  etc. confirmed on the Mac via `psql \dt` (8 Identity tables present).
- Seed user created via `DatabaseSeeder` reading `SeedUser:Email`/
  `SeedUser:Password` from user-secrets (public registration stays off, D017).
  One failed attempt hit Identity's password policy (12+ chars, mixed case,
  symbol) — not a bug; user retried with a compliant password.
- Login flow verified end-to-end on the Mac via curl: `POST /auth/login` sets
  the auth cookie, `GET /auth/me` returns the signed-in user using that
  cookie. This also confirms the global fallback authorization policy and the
  cookie auth transport (D016) are working together as intended.
- Owner-scoping infrastructure added: `ICurrentUser` (`Raqam.Application.Common`)
  and its implementation `CurrentUser` (`Raqam.Api.Services`, via
  `IHttpContextAccessor` + `ClaimTypes.NameIdentifier`), registered in
  `Program.cs` (`AddHttpContextAccessor` + `AddScoped<ICurrentUser, CurrentUser>`).
  Build and tests pass (no entities exist yet to call it from — real exercise
  comes in M3 when owner-scoped records are introduced).
- CSRF protection added (D018): ASP.NET Core antiforgery, double-submit header.
  `GET /auth/csrf-token` issues the token; `POST /auth/login` is exempted
  since no session exists yet to validate against. Two problems along the
  way, both fixed: (1) a namespace mistake —
  `AutoValidateAntiforgeryTokenAttribute`/`IgnoreAntiforgeryTokenAttribute`
  are in `Microsoft.AspNetCore.Mvc`, not `.Mvc.ViewFeatures` as first
  guessed; (2) a deeper problem — even with the right namespace,
  `AutoValidateAntiforgeryTokenAttribute` failed at request time
  (`No service for type ...AutoValidateAntiforgeryTokenAuthorizationFilter
  has been registered`) because that attribute needs MVC view-engine DI
  registrations that only `AddControllersWithViews`/`AddMvc` set up, which
  this API-only project (`AddControllers`) doesn't have. Replaced with a
  project-written `CsrfFilter` (`Raqam.Api.Validation`) that calls
  `IAntiforgery.ValidateRequestAsync` directly, and a `[SkipCsrfValidation]`
  marker attribute replacing `[IgnoreAntiforgeryToken]`. Build and tests pass
  after the fix.
- Rate limiting added (D019) on `POST /auth/login`: built-in
  `Microsoft.AspNetCore.RateLimiting`, fixed-window limiter keyed by client
  IP, 5 attempts/minute, `429` beyond that. Build and tests pass.
- Three automated tests added, closing out most of M2 Part 2 verification:
  `AuthorizationTests.Me_WithoutAuthentication_ReturnsUnauthorized` (401),
  `RateLimitingTests.Login_SixthAttemptWithinAMinute_ReturnsTooManyRequests`
  (429, D019), and `CsrfTests` (`Logout_WithoutCsrfToken_IsRejected` /
  `Logout_WithValidCsrfToken_Succeeds`, D018). `CsrfTests` creates and
  deletes its own throwaway user via `UserManager` rather than using the
  real seed credentials, which live only in the user's secrets. Only two
  Part 2 items remain, both genuinely blocked rather than skipped: 2FA
  verification (2FA isn't built) and the cross-user-id test (needs an
  owner-scoped entity from M3).
- TOTP 2FA added (D020), the last deferred M2 Part 1 item: a new
  `TwoFactorController` (`api/v1/auth/two-factor`) with `Status`, `Setup`,
  `Enable`, `Disable`, `Verify`, and `RedeemRecoveryCode`, built entirely on
  Identity's own `UserManager`/`SignInManager` TOTP and recovery-code
  mechanisms (no hand-rolled crypto). `Setup` returns the shared key plus an
  `otpauth://` URI for the frontend to render as a QR code. `Enable` issues 10
  recovery codes. `Verify`/`RedeemRecoveryCode` are `[AllowAnonymous]`,
  `[SkipCsrfValidation]`, and share the `"login"` rate-limit policy (D019),
  since they complete a login rather than acting on an existing session. Six
  new contract records added under `Contracts/Auth/`.
- Two automated tests added in `TwoFactorTests.cs`, closing the remaining
  2FA item in M2 Part 2: `EnableAndDisable_RoundTrip_UpdatesStatus` and
  `Login_WithTwoFactorEnabled_RequiresVerifyToCompleteSignIn` (full login →
  2FA-required → verify → authenticated flow). Both create and delete their
  own throwaway test user via `UserManager`, reimplementing RFC 6238 TOTP
  code generation and RFC 4648 Base32 decoding directly in the test (Identity's
  own `Rfc6238AuthenticationService` is internal). Build and tests pass, all 7
  green. Only one M2 Part 2 item remains, and it's genuinely blocked rather
  than skipped: the cross-user-id test, which needs an owner-scoped entity
  from M3.
- Process note: pushing a file to the Mac via the device bridge repeatedly
  reported success while the old content stayed on disk (silent push
  failure, same class of issue as earlier sessions, but far more frequent
  this session — happened on `Program.cs`, `AuthController.cs`, and
  `.ai/TASKS.md`/`.ai/DECISIONS.md` multiple times each). Standing practice
  going forward: after every push, re-stage the file and read its actual
  content (not just byte count/mtime, which can also look changed without
  the real content landing) before relying on it or telling the user to
  build; retry (plain, then `force: true`) until a content read confirms
  the push actually landed.

**Verification:**

- User-confirmed via shared output: Identity tables exist; seed user created;
  login → `/auth/me` round-trip succeeds with the cookie; `dotnet build` +
  `dotnet test` pass after owner-scoping, after CSRF, after rate limiting,
  and after TOTP 2FA (four separate confirmed build/test cycles, the last
  with all 7 tests green including the two new 2FA tests).

- README updated with an Authentication section: seed-user setup, the
  CSRF/login/me curl flow, and a full 2FA enrollment walkthrough
  (`setup` → authenticator app → `enable` → recovery codes), plus the shared
  login/2FA rate limit. M2 Part 3 documentation is now complete: all of
  D016–D020 were recorded as each decision was made, and this entry closes
  out the session log.
- M2 marked `[x]` in `ROADMAP.md`. The only item from its original
  verification list not actually run — "ownership tests pass" — is recorded
  there as carried forward to M3 rather than outstanding M2 work, since
  there is no owner-scoped entity yet to test against.

**Not done:** nothing further within M2's own scope. M3 has not been
started: `TASKS.md` still holds the M2 checklist and needs replacing with
the M3 checklist (including the carried-forward ownership test) before M3
work begins.

**Next:** open M3 — read spec §11 Phase 3, discuss any open M3 decisions
with the user, and replace `TASKS.md` with the M3 checklist (Accounts,
Categories, Transactions, balance calculation, the ownership test carried
over from M2).

## 2026-11-10 — Session 3: M0 closed, M1 opened

**Context:** The user reported that everything was good on the Mac and that
the project is pushed to GitHub.

**What changed:**

- M0 marked `[x]`; M1 marked `[~]`. `TASKS.md` replaced with the M1 checklist.
- B002 and B003 moved to Resolved.
- No application code changed.

**M0 task summary (archived from `TASKS.md`):** folder inspected; nothing to
migrate from `ExpenseTracker`; solution with four projects and references;
Vite + React + TypeScript + Tailwind frontend; `.gitignore`, `.env.example`,
README; build, API start, frontend build/lint/start verified in the AI
workspace; Mac verification and Git push confirmed by the user.

**Verification:**

- User-confirmed: the M0 checks pass on the Mac; repository pushed to GitHub.
- Verified by the AI: a `.git` directory exists in the project folder.
- Not seen by the AI: command output, tool versions, the commit history, the
  remote URL.

**Later in the same session (M1 started):**

- User ran on the Mac (output shown to the AI): added
  `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.3 to Infrastructure and
  `Microsoft.EntityFrameworkCore.Design` 10.0.14 to Api, no warnings. The
  output shows .NET SDK 10.0.402 and PostgreSQL 17.10.
- User created the local role and database `raqam_dev` and showed a successful
  connection as `raqam_dev`. The local admin user is `postgres`
  (password-authenticated).
- AI wrote, unbuilt: `Infrastructure/Persistence/RaqamDbContext.cs`,
  `Infrastructure/DependencyInjection.cs` (`AddInfrastructure`),
  `Api/HealthChecks/DatabaseHealthCheck.cs`, and a new `Api/Program.cs` mapping
  `/health`. These could not be compiled in the AI workspace (B004).

- User set the connection string with user-secrets, built, ran the API, and
  showed `curl -i http://localhost:5196/health` returning `200 OK` with body
  `Healthy`. This verifies the AI-written code compiles and reaches the
  database on the Mac. The build output itself was not shown.

**Not done:** confirmation that `PingController` was deleted; initial
migration; exception handling; validation; OpenAPI; logging; test project.

**Next:** install `dotnet-ef` as a local tool, create and apply the initial
migration.

## 2026-11-10 — Session 2: Phase 0 skeleton scaffolded

**Context:** The user confirmed there is nothing to migrate from any earlier
`ExpenseTracker` work and asked to scaffold from scratch and start building
per the plan. The AI had no shell on the developer's Mac, so the skeleton was
generated and checked in the AI's Linux workspace and the files were copied
into the project folder.

**What changed:**

- `backend/Raqam.sln` (classic `.sln` format) with `Raqam.Domain`,
  `Raqam.Application`, `Raqam.Infrastructure`, `Raqam.Api`, all `net10.0`, and
  project references in the specified direction. No NuGet packages.
- `Raqam.Api`: `AddControllers` / `MapControllers`, one placeholder
  `PingController` at `GET /api/v1/ping`, `launchBrowser` turned off.
  Controllers chosen over minimal APIs (D010).
- `frontend/raqam-web`: Vite `react-ts` template (React 19, TypeScript 7,
  Vite 8, oxlint), Tailwind CSS 4 via `@tailwindcss/vite`, starter demo content
  replaced by a placeholder Raqam page.
- Root `.gitignore`, `.env.example`, `README.md`; frontend `.env.example`.
- B001 resolved (user-confirmed). B004 opened (AI workspace limits).

**Verification (AI workspace only: Ubuntu, .NET SDK 10.0.114, Node 22.23.4):**

- Tested: `dotnet build Raqam.sln` — 0 warnings, 0 errors.
- Tested: API started; `GET /api/v1/ping` returned HTTP 200 with
  `{"service":"Raqam.Api","status":"ok"}`.
- Tested: `npm run build` and `npm run lint` clean; dev server returned
  HTTP 200; Tailwind utility classes present in the built CSS.
- Not tested: anything on the developer's Mac (macOS, SDK 10.0.402 reported).
  The page was not viewed in a browser.
- User-confirmed: nothing to migrate from `ExpenseTracker`.

**Not done:** tool-version check on the Mac (B002); `git init` and first
commits (B003); M0 is therefore still in progress. M1 was not started: it needs
NuGet packages and a local PostgreSQL, which the AI workspace cannot reach
(B004).

**Next:** the user runs the "On the developer's Mac" checks in `TASKS.md` and
initializes Git. Once confirmed, close M0 and begin M1 (EF Core + Npgsql,
configuration, exception handling, `/health`, first migration) with the user
running `dotnet` commands locally.

## 2026-11-10 — Session 1: Project memory initialized

**Context:** First AI session on Raqam. The user supplied the baseline project
specification (v1.0, dated 10 November 2026) and asked for the `.ai/`
project-memory system. No prior `.ai/` existed.

**What changed:**

- Read the full specification.
- Inspected the Raqam project folder through the desktop bridge: a recursive
  listing returned no entries. There was no code, solution, frontend, README,
  package manifest, test, or documentation to inspect.
- Created `.ai/` with `PROJECT.md`, `CONTEXT.md`, `ROADMAP.md`, `TASKS.md`,
  `PROGRESS.md`, `DECISIONS.md`, `BLOCKERS.md`.
- Saved an unmodified copy of the specification to
  `docs/raqam-project-specification.md` so future sessions can read the
  authoritative scope from inside the repository.
- Recorded the specification's confirmed decisions as D001–D008, and the
  project-memory layout as D009.

**Verification:**

- Implemented: nothing (no application code written, by instruction).
- Tested: nothing. No build, test, or run command was executed; none exists.
- Verified: the folder listing was empty.
- Not verified: whether `.git` exists (the listing may omit hidden entries);
  the tool versions reported in the specification; the existence or location
  of the earlier `ExpenseTracker` directory.
- User-confirmed: nothing beyond the specification's contents.

**Not done:** every M0 task except the first inspection item. No commands were
run on the user's machine.

**Next:** continue M0 at `TASKS.md` Part 1 — confirm the folder state with
`pwd` / `ls -la`, resolve B001 (`ExpenseTracker`) and B002 (tool versions)
with the user, then scaffold.


## 2026-11-10 — Session 3 (continued): exception handling and OpenAPI written

**Context:** Continuing M1 Part 2 after the initial migration was applied and
verified.

**What changed:**

- AI wrote, unbuilt: `Api/ErrorHandling/GlobalExceptionHandler.cs`
  (`IExceptionHandler` implementation returning ProblemDetails; includes the
  exception detail only when `IHostEnvironment.IsDevelopment()`).
- `Api/Program.cs` updated to register `AddExceptionHandler<GlobalExceptionHandler>()`,
  `AddProblemDetails()`, `UseExceptionHandler()`, and `AddOpenApi()` /
  `MapOpenApi()` (Development only). D012 records the OpenAPI package choice.
- None of this has been built on the Mac yet; `Microsoft.AspNetCore.OpenApi`
  is not yet added as a package reference.

**Verification:** Not yet attempted. Not implemented, tested, or user-confirmed.

**Not done:** adding the `Microsoft.AspNetCore.OpenApi` package; building;
checking `/openapi/v1.json`; triggering an exception to confirm the
ProblemDetails shape; request validation; logging; test project.

**Next:** user adds the OpenAPI package, builds, and checks the new
endpoints.


## 2026-11-11 — Session 4: request validation, logging, and a test project

**Context:** Continuing M1 Part 2 after the previous session's exception
handling and OpenAPI work was verified and ready to commit.

**What changed:**

- AI wrote, unbuilt: `Api/Validation/ValidationFilter.cs`; `Program.cs`
  updated to wire it in, configure console logging by environment, and expose
  `public partial class Program` for test discoverability; new test project
  `backend/tests/Raqam.Api.Tests` with one integration test
  (`HealthEndpointTests`) against the real local database; `Raqam.Api.csproj`
  updated with `FluentValidation.DependencyInjectionExtensions` and an
  `InternalsVisibleTo` entry for the test project.
- D013 (validation approach) and D014 (logging approach) recorded.
- None of this has been built, and the test project has not been added to
  `Raqam.sln` yet.

**Verification:** Not yet attempted on the Mac.

**Not done:** adding the FluentValidation package and restoring; adding the
test project to the solution; running `dotnet test`; README and
`docs/architecture.md` updates; the commit from the previous session (unclear
whether it happened).

**Next:** user adds the FluentValidation package, adds the test project to
the solution, builds, and runs the tests.


## 2026-11-11 — Session 4 (continued): EF Core version pin, and a sync mistake

**Context:** Fixing the MSB3277 version-conflict warning from the previous
build.

**What changed:** added an explicit `Microsoft.EntityFrameworkCore` 10.0.14
`PackageReference` to `Raqam.Infrastructure.csproj` (D015).

**Mistake and correction (important for future sessions):** the AI's local
copy of `Raqam.Infrastructure.csproj` had drifted from the real file — it
never reflected the `Npgsql.EntityFrameworkCore.PostgreSQL` package the user
had added directly on the Mac with `dotnet add`. Editing the stale local copy
and pushing it overwrote the real file, deleting that package reference and
breaking the build (32 compile errors — EF Core types not found). This was
caught by re-staging and reading the device file immediately after, and fixed
by writing the full corrected content (both package references) back. The
first corrective push also silently failed to take effect (device reported
"written" but the file was unchanged); a second push with `force: true`
worked, verified by re-staging before telling the user to rebuild.

**Lesson recorded:** before editing any `.csproj`, `.sln`, or tool-manifest
file that the user also edits directly (via `dotnet add`/`dotnet tool
install`/`dotnet sln add`), stage and read the live file on the Mac first —
never assume the AI's local copy is current. After pushing such a file back,
re-stage it to confirm the write actually landed before telling the user to
build.

**Verification:** user ran `dotnet build Raqam.sln` and reported success —
MSB3277 is gone.

**Not done:** README and `docs/architecture.md` updates; confirming no
secrets are in `git status`; a Session 3/4 commit and push (unclear whether
one has happened since the "everything is good" push in Session 3).

**Next:** update README's run instructions (database setup, user-secrets,
migrations, tests), consider a short `docs/architecture.md`, confirm `git
status` is clean of secrets, then close M1 Part 3/4 and open M2.


## 2026-11-11 — Session 4 (continued): M1 closed, M2 opened

**What changed:** README updated with database setup, user-secrets,
migration, and test-run instructions; `docs/architecture.md` created
summarizing the project split and M1's cross-cutting pieces. User confirmed
`git status` has no secrets staged. M1 marked `[x]` in `ROADMAP.md`; M2
marked `[~]`. `TASKS.md` replaced with the M2 checklist (ASP.NET Core
Identity, TOTP 2FA, owner scoping, CORS/CSRF, rate limiting).

**M1 summary:** EF Core + Npgsql configured against the Mac's local
PostgreSQL (D011); initial (empty) migration applied; `/health` with a real
database check; global exception handling returning ProblemDetails;
FluentValidation wired through a custom filter (D013, no validators yet);
environment-based console logging (D014); OpenAPI document in Development
(D012); an integration test project exercising `/health` against the real
database; an EF Core package-version conflict found and fixed (D015). One
process note: an AI edit briefly broke `Raqam.Infrastructure.csproj` by
editing a stale local copy; caught and corrected within the session (see the
mistake entry above). Controllers over minimal APIs (D010) carried over from
M0.

**Verification:** all user-confirmed via shared command output — build,
`/health`, `/openapi/v1.json`, `dotnet test` (1/1 passing), and `git status`.

**Not done:** anything in M2. The two open decisions (auth transport, public
registration) have not been discussed with the user yet.

**Next:** discuss and record the M2 Part 0 decisions, then add ASP.NET Core
Identity.
