# TASKS.md — Current milestone checklist

## M9 — Reports, exports and notifications

Source: spec §§3.7, 3.11–3.12, 6.2–6.3, 7.11–7.12, 11 Phase 9.
Opened 2026-12-27 after M8 acceptance and commit `0dfeab8`.

### Part 1 — Read-only reports and CSV exports

- [x] Shared owner-scoped ledger filters, bounded inclusive dates, calendar day/week/month/year periods, zero-filled partial buckets.
- [x] Ordinary income, expenses and net savings trend; separate transfer and four debt movement totals. Category parent roll-up and account breakdown; monthly budget performance reuses existing spending math (D072).
- [x] Authenticated report endpoints, no-store financial responses, validation, transaction export and account history with signed movement, selected report exports.
- [x] CSV typed cells, UTF-8 BOM, invariant decimal/date formatting, quoting, formula protection for untrusted text, hard 10,000 transaction row cap; no new dependencies (D073).
- [x] Build (0 errors/warnings) and 16 pure cases verified via in-process harness.
- [x] User ran full API suite against local PostgreSQL: 210 passed, zero failed/skipped (2026-12-27). No migration needed.
- [x] Reports screen with six report types, date/grouping/account/category filters, separate ordinary and other ledger movement totals, monthly budget view, responsive tables and paginated period rows.
- [x] Credentialed CSV actions for selected report, filtered transactions, all account history and selected budget month; error/session handling, shared ledger/report cache invalidation.
- [x] Frontend production build, lint and 46 focused/regression tests passed.
- [x] Full frontend regression: 423/423 passed across 30 files after the existing Budgets timing test was made deterministic.
- [x] User confirmed the live reports and CSV walkthrough (2026-12-27).

### Part 2 — XLSX and PDF

- [x] Bounded dependency-free OOXML writer, typed numbers and dates, inert inline text, exact-text fallback for large amounts, freeze/auto-filter, format tests (D076).
- [x] User reviewed and confirmed QuestPDF Community License eligibility; pinned QuestPDF 2026.9.2, embedded OFL Arabic/Urdu fallback, paginated PDF writer (D075).
- [x] PDF/Excel validators, authenticated endpoints, existing scoped data and error handling; add pure and integration tests.
- [x] CSV/Excel/PDF format selector on all four export locations; frontend build/lint and 21 focused report/export tests passed.
- [x] 34 pure report/CSV/XLSX cases directly compiled/invoked and ZIP/XML inspected; not a standard API test run.
- [x] Frontend regression coverage: 431/433 in full run (two existing CSV import timeouts); unchanged imports file passed 10/10 isolated. All 433 distinct cases passed across the two runs; clean single run pending user-side if desired.
- [x] User ran local API suite after restore: 238 passed, zero failed/skipped, build succeeded with 10 warnings. PDF native renderer integration passed.
- [x] User confirmed everything works when accepting M9; native Mac API tests passed. Individual file inspection was not independently observed. Linux native dependency smoke remains M10.

### Part 3 — Persistent in-app notifications

- [x] D077: explicit owner-authenticated CSRF POST refresh, Pakistan calendar, observed-state reminders, configurable warning/milestone percentages and lead times, stable per-event keys, read-only inbox/history.
- [x] Owner-scoped notifications and one preference profile per owner; EF-generated AddNotifications migration, unique owner/event index, check constraints and owner cascade. No financial schema modifications.
- [x] Budget warning/limit, recurring upcoming, debt due/overdue, savings milestone/completion; idempotent concurrent inserts, read-one/read-all, paginated unread counts, preferences GET/PUT; pure, authorization, CSRF, ownership and integration tests written.
- [x] API test project build succeeded (0 errors, 5 existing NuGet audit warnings); 16 pure notification cases and migration/model check passed in-process (17/17).
- [x] User ran local API suite against PostgreSQL: 266/269 passed; three failures were HTTP 429 in CSRF fixture login setup.
- [x] CSRF fixture uses existing test-only ApiFactory login allowance; dedicated RateLimitingTests remains on default policy.
- [x] User reran full PostgreSQL API suite after CSRF fixture fix: 269/269 passed, 0 failed/skipped (10 existing warnings), 2026-12-27.
- [x] Inbox and owner-scoped navbar badge on desktop/mobile; URL unread filter and server pagination, read-one/read-all, related links, preference form with full-profile validation and discard.
- [x] Single foreground refresh poller (60s), startup/refocus/reconnect and relevant financial writes; error and manual retry; no ledger side effects.
- [x] Frontend production build and lint passed; focused inbox/routing tests 28/28 before final regression run.
- [x] Final focused run: 12/12 passed with one worker (11 notification cases plus budget mutation refresh assertion); bounded 5s UI wait for new tests, 20s runner timeout for focused verification.
- [x] User confirmed full frontend regression 446/446 and everything works (2026-12-27); prior sandbox run had timeouts under severe load.

### Part 4 — Acceptance

- [x] API integration, report/export format and formula-protection tests passed in user suite (269/269); user accepted M9.
- [x] API tests cover deduplication and preferences; user confirmed everything works.
- [x] README, architecture and roadmap updated; M9 closed on user confirmation.

### Carried-over follow-ups

- [ ] Independent M6/M7/M8 browser visual/contrast/responsive audit (feature walkthroughs confirmed).
- [ ] M10 configure/verify production recurring trigger; no public posting endpoint.
