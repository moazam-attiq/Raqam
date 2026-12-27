# TASKS.md — Current milestone checklist

## M8 — Savings goals and debts

Source: spec §3.9–3.10, §4, §6.2/6.4, §7.9–7.10, §11 Phase 8.
Goal: virtual goal planning and history, and owner-scoped lending/borrowing
balances and settlements using real linked account movements without double
counting. Opened 2026-12-17 (session 16) after M7 user acceptance.

### Part 0 — Accounting and lifecycle decisions

- [x] Virtual savings only; real transfers remain ordinary transfers (D068).
- [x] Append-only positive contribution/reversal events; full single reversal, auto-completion from total, archive retains history (D068).
- [x] Debt origination/repayment use protected distinct ledger entry types and immutable linkage; exclude from income/expense, budget, reporting and normal CSV matching. Preserve historical money fields (D069).
- [x] Owner scoping, scoped idempotency keys and atomic saves with aggregate/account concurrency checks (D070).
- [x] Persist constraints and update all ledger/report consumers (Parts 2–3); actual DB verification remains below.

### Part 1 — Domain

- [x] Savings goal, immutable contribution/reversal history and derived progress/status.
- [x] Debt aggregate, direction, linked origination/repayment movements, derived outstanding/settled/due status.
- [x] Tests: 43 new cases covering precision, ownership, dates, archive/reversal, partial/full/overpayment, all signed directions and reserved-source validation. Both test projects build 0 warnings/errors; all 391 domain cases pass in a direct in-process harness (not VSTest).
- [x] User confirmed 392/392 standard domain tests passed, including new creation-identity coverage.

### Part 2 — Application and infrastructure

- [x] Owner-scoped goal CRUD/archive, history and idempotent add/reverse.
- [x] Owner-scoped debt list/detail/create/metadata edit, principal/repayment creation and history, idempotency and no-overpayment.
- [x] Atomic debt + ledger save and balance guard; unique owner-scoped links and request keys, xmin/aggregate write conflict handling.
- [x] Account balance/history, income/expense counts, dashboard/monthly totals, budgets, import duplicate matching, generic transaction mutation restrictions, transaction DTOs.
- [x] EF configurations and generated additive migration `20261217131215_AddSavingsGoalsAndDebts` (offline). Remove temporary DebtId/DebtRepaymentId ignores; expand transaction type column beyond 20 characters for DebtRepaymentReceived and update check constraints.
- [x] Two offline EF model checks (migration snapshot and aggregate/child tracking) pass.
- [x] User supplied green standard runs against local database: 392/392 domain and 185/185 API tests (577 total). The M8 API tests require the migrated schema.

### Part 3 — API

- [x] Savings and debt controllers; authentication, CSRF, validation, ownership, status and conflict behaviour.
- [x] Integration tests written for complete/archived goal history, debt partial/full/overpayment, duplicate retry and concurrent writes, transaction-source protection and no double counting.

### Part 4 — Frontend

- [x] Goals list/detail/create/edit/archive, contribution/reversal, progress/history.
- [x] Debts list/detail/create/edit, repay, settled/due/overdue, history.
- [x] Existing transaction/dashboard recent/account history display protected debt entries, signed amounts, filter types and debt balance breakdown; no ordinary edit/delete.
- [x] Dashboard goal progress and outstanding lent/borrowed reminders (due/overdue filter link).
- [x] Compatibility changes: frontend build/lint pass; 394/394 tests pass.
- [x] Dedicated M8 frontend build/lint passed; full regression 407/407, followed by final focused planning suite 15/15 (four added after full-run discovery, 411 distinct cases).
- [x] Real-browser user walkthrough confirmed by user ("yeah everything works").

### Part 5 — Close-out

- [x] Update README/architecture and notes (status to finalize after user walkthrough).
- [x] Verify goal and debt balances, no double counting, partial/full repayments; user accepts.

### Carried-over follow-ups

- [ ] Independent M6/M7 full-browser axe/colour-contrast/responsive audit (feature walkthroughs confirmed by user).
- [ ] M10 configure/verify production recurring wake/trigger; no public posting endpoint.
