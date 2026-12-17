# TASKS.md — Current milestone checklist

## M7 — Recurring transactions

Source: spec §3.8, §6.2 (RecurringTransactions), §7.8, §11 Phase 7 and §16 decisions.
Goal: schedule regular income and expenses, generate due transactions exactly once,
and give the user visibility into upcoming and missed occurrences.

Opened 2026-12-17 (session 11), following the user's confirmation of the M6 browser
sample walkthrough. M6 is archived in `TASKS-M6.md`.

### Part 0 — Decisions (accepted by user, D062–D064)

- [x] Scheduler mechanism: scoped API background worker + production external trigger (hosted configuration/verification pending)
- [x] Monthly dates: clamp to last day in short months, preserve original anchor
- [x] Catch-up following downtime: explicit oldest-first review, generate or skip; never implicitly backfill
- [x] Define PKT due date, pause/resume, inclusive end, edit/cancel and balance/archived references; generation integration verified in prior suite
- [x] Record decisions in DECISIONS.md before implementing generation

### Part 1 — Domain

- [x] Recurrence entity and frequency/status rules (income and expense; monotonic resolved date)
- [x] Calendar calculations: daily, weekly, monthly, month-end, leap year, inclusive end date
- [x] Tests authored and compiled; all 40 new cases passed through an in-process reflection harness invoking the xUnit tests directly
- [x] User ran the standard `dotnet test tests/Raqam.Domain.Tests` locally: **345/345 passed**, no skipped (2026-12-17).

### Part 2 — Application and Infrastructure

- [x] Owner-scoped CRUD and pause/resume/cancel (version-checked)
- [x] Due occurrence generation through normal transaction domain and ledger rules (manual approval and internal automatic entry point)
- [x] Unique occurrence identity and atomic transaction creation implemented and verified by real-DB tests
- [x] Generation retry, xmin concurrency protection and chosen catch-up behaviour implemented; integration tests passed
- [x] Repository/configuration, DI, and migration `20261217122232_AddRecurringTransactions` generated; schema exercised by user’s passing integration suite
- [x] User ran full `dotnet test`: **509/509 passed**, no skipped (2026-12-17); recurring schema and integration exercised.

### Part 3 — API and scheduling

- [x] Recurring transactions controller (GET/POST/GET id/PUT, pause/resume/cancel, generate/skip). GET includes due-today/missed state; UI integration pending
- [x] Automatic worker: initial and 60-second sweeps, PKT date, separate scopes, expected failure isolation, cancellation and scan retry; no implicit backfill.
- [x] Owner-scoped GET list/detail eligibility snapshot for due or missed dates (archived references, category mismatch, insufficient balance).
- [x] Local launch profiles enable worker; test hosts force it off. Deployment remains opt-in after migration.
- [ ] Configure and verify reliable external wake/trigger on production host (M10; no public posting endpoint).
- [x] API tests authored: ownership, CRUD, lifecycle, automatic due generation entry point, missed approval, idempotency/deletion and concurrent approval, unique constraint, invalid/archived references and insufficient balance; prior suite passed
- [x] Real API integration and full backend tests pass for Part 2 (509/509, user output).
- [x] Updated backend compiles with zero warnings/errors; five new worker tests pass via temporary in-process harness (standard VSTest blocked by sandbox).
- [x] User ran updated full backend suite: **515/515 passed**, 0 failures/skips (2026-12-17), including new worker and blocked-status coverage.

### Part 4 — Frontend

- [x] Recurring transactions list/route/nav, creation/editing, lifecycle confirmations and exact-date generate/skip; generated transactions identified in ledger.
- [x] Dashboard next five active recurring schedules ordered by attention/date; action-required link and explicit review of missed/blocked occurrences.
- [x] Dashboard notice and signed-in polling for schedule changes, ledger invalidation on observed generation; full notification inbox deferred to M9.
- [x] Frontend build/lint and full suite: **389/389 tests**, 27 files (`npm test -- --maxWorkers=2`); includes 21 recurring-feature cases and new route case.
- [ ] Independent real-browser accessibility, colour contrast and responsive verification (sandbox loopback/browser restriction); feature walkthrough confirmed, independent audit remains a follow-up.

### Part 5 — Verification and close-out

- [x] User confirmed the real-API walkthrough works and requested M8; automated tests and replay/idempotency pass.
- [x] Update README, architecture, DECISIONS, PROGRESS and ROADMAP for implemented frontend; final close-out after user walkthrough.
- [x] Closed 2026-12-17 (session 16) on user confirmation and passing suites; hosted trigger and independent visual audit carried forward explicitly.

### Carried-over follow-up

- [ ] M6 full browser axe/colour-contrast and responsive checks (local sandbox limitation); sample workflow confirmed by user.
