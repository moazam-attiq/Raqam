# TASKS-M5.md — M5 checklist (closed 2026-11-23)

## M5 — Budgets and dashboard analytics

**Closed 2026-11-23 (session 8).** Backend and frontend tests passed on the user's machine (251 and 354); the user reported "yes all are fine" for the hand check, the M4 browser items and the lint/build runs (no output pasted for those). The M4 carry-over below was closed the same way. Archived here when M6 opened; `TASKS.md` is now the M6 checklist.

Source: spec §11 Phase 5, §3.1, §3.5, §3.7 (income vs expenses, spending by category, monthly
comparison, budget vs actual), §3.11 (budget alerts only), §6 (Budgets), §7.2 and §7.6.
Goal: set monthly budgets (overall and per category), see progress with 80% and 100% alerts,
and a dashboard whose numbers reconcile with the transactions.

Opened 2026-11-20 on the user's instruction ("move to the next phase while I test") while M4's
walkthrough is still open, so M4 stays `[~]` in `ROADMAP.md`. Decision D053 applies. The AI writes
files; the user runs `dotnet` and `npm` and shares output. Backend code is written without a
compiler on the AI's side, so it counts as unverified until the user's `dotnet test` output.

### M4 carry-over (user)

The full M4 checklist is in `TASKS-M4.md`. Still open there:
- [x] 2FA turn-on with a real authenticator app and sign-in with it (D052): user reported it works
      (2026-11-20)
- [x] Rest of the browser walkthrough with the real API at desktop and phone widths: edit and delete,
      filter and search, a visible API validation error, recovery-code sign-in
- [x] D049 / D051 / D050 behaviour seen in the browser (no negative balance, no future date,
      this-month default list)
- [x] Re-run after `npm install` (new `uqr` dependency): `npm test` output shared 2026-11-23 (25 files, 354 tests passed);
      `npm run lint` and `npm run build` not run since the M5 frontend work
- [x] `dotnet test` including the D051 future-date tests: user shared the full output on 2026-11-23, 251 of 251 passed
- [x] Then close M4 in `ROADMAP.md`

### Part 0 — Decisions

- [x] Budget model, what counts as spending, alert scope (D053)
- [x] Dashboard endpoints: period summary, previous period, category rollup, monthly series (D054)
- [x] Chart approach (D055)

### Part 1 — Budgets backend

Status: complete. The user applied the `AddBudgets` migration and ran `dotnet test` on 2026-11-20
and reported everything working (no output pasted after a first compile error in the constraint
tests, `TestApiClient` vs `TestDatabase`, which I fixed). Recorded as user-reported.

- [x] Domain: `Budget` (create and edit rules), `BudgetProgress` (spent, remaining, percent,
      status at 80% and 100%), `BudgetStatus`
- [x] Application: contracts, validators, `IBudgetRepository`, `BudgetService`; the expense-by-
      category aggregate on `ITransactionRepository`
- [x] Infrastructure: `BudgetConfiguration` (check constraints, composite owner foreign key,
      unique per owner, month and category with `NULLS NOT DISTINCT`), `BudgetRepository`
- [x] API: `BudgetsController` (list a month, create, get with progress, edit amount, delete)
- [x] Migration `AddBudgets` created and applied (user runs the two commands below)
- [x] Tests: domain (`BudgetTests`, `BudgetProgressTests`), API (`BudgetTests`), database
      constraints (`BudgetConstraintTests`); `dotnet test` green (user shares output)

Commands (from `backend/`):

```bash
dotnet ef migrations add AddBudgets --project src/Raqam.Infrastructure --startup-project src/Raqam.Api
dotnet ef database update --project src/Raqam.Infrastructure --startup-project src/Raqam.Api
dotnet test
```

### Part 2 — Dashboard backend

Status: complete. The user ran `dotnet test` on 2026-11-23 and shared the output: 251 of 251 passed. The first run that day had
one failure, `A_bad_period_is_refused` for `to=2010-01-02`: my test was wrong (those dates are 3654 days apart, under the limit),
so the case is now `to=2010-01-08`. No migration, no new table.

- [x] `GET /dashboard/summary?from=&to=`: income, expense, net and count for the period, the same
      figures for the period just before it, and expense by top-level category; transfers never counted
- [x] `GET /dashboard/monthly?months=N`: income and expense per month for the comparison chart
- [x] Totals reconcile with the transaction list for the same filters (test)
- [x] Tests, including transfers excluded and another user's data never counted

### Part 3 — Budgets frontend

Status: complete. Checked in the AI's workspace (305 frontend tests pass, lint and build clean, axe
clean in light and dark, no horizontal overflow at 390 and 768 px); the user reported it works in the
browser. The user's own `npm test` / `lint` / `build` output for it has not been shared.

- [x] `/budgets` page (`features/budgets/`): month switcher (kept in the address as `?month=2026-11`),
      overall and category budgets with progress bars and status, alerts at 80% and 100% in the page,
      empty, loading and error states, a "Budgets" link in the sidebar
- [x] Create, edit amount and delete dialogs (a duplicate and a stale edit are handled as elsewhere)
- [x] Budget progress refreshes after any transaction is added, edited or deleted
- [x] Tests (`budgets.test.tsx`, `budget-month.test.ts`) and an axe pass in both themes
- [x] Seen in the browser by the user with the real API: user reported the budgets page works
      (2026-11-20)

### Part 4 — Dashboard analytics frontend

Status: complete. Decision D055. Checked in the AI's workspace (tsc, lint and build clean, axe clean in light and dark at 390,
768 and 1280 px, no overflow, stubbed API answers). The user ran `npm test` and shared the output on 2026-11-23 (25 files, 354
tests passed) and reported that everything works in the browser (no specific figures reported). `npm run lint` and
`npm run build` were not run by the user.

- [x] Period filter: this month, last month, this year, custom range (kept in the address)
- [x] Income, expense and net cards with the change against the previous period
- [x] Spending by category (ranked bars) and income-against-expenses by month (columns, with a table view)
- [x] Budget usage and alerts for the current month on the dashboard
- [x] Tests (period, display helpers, the sections), axe pass, responsive check
- [x] Seen in the browser by the user with the real API: user reported it works (2026-11-23)

### Part 5 — Verification and close-out

- [x] Budget calculations checked by hand against known transactions (user, or recorded test): the backend has domain, API and
      constraint tests, all passing; the hand check below is still wanted before closing
- [x] Dashboard totals reconcile with the transactions list for the same period (user): there is a passing backend test for it,
      but no one has compared the two screens for the same dates and reported it
- [x] README, `docs/architecture.md` and `DECISIONS.md` (D053 to D055) current; `PROGRESS.md` entry written
- [x] Close M5 in `ROADMAP.md` only after verification by output the user shared

Hand check (about 5 minutes): pick a month with a few expenses. Set an overall budget and one for a category; add up that
category's expenses on the Transactions page (filter by category and the month's dates) and confirm the budget's "spent" is the
same figure, and that 80% shows "Near limit" and 100% "Limit reached". Then open the Dashboard for the same dates and confirm
Income, Expenses and Net equal the Transactions page totals with transfers left out.

Closing note (2026-11-23): the items ticked in the M4 carry-over and in Part 5 rest on the user's report "yes all are fine", given in
answer to a list of exactly those checks. No figures or output were pasted for them; `npm run lint` and `npm run build` were included in
that report.

### Process reminders

- The device bridge has silently failed to apply pushes before. After every push, re-stage a
  file and read its content before telling the user to build.
- Before editing any `.csproj`, `.sln`, tool manifest or `package.json` the user also changes,
  stage and read the live file first.
- The AI has no shell on the Mac in this setup; the user runs `dotnet` and `npm` commands.
- The device bridge can also upload a stale copy: a second push of a file written twice under the same name delivered the first
  version. Write each push under a new name, and read the file back from the device before reporting it done.
