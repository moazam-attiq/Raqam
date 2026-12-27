# Architecture

Raqam is a layered modular monolith (spec §5): one ASP.NET Core API, one
PostgreSQL database, no microservices. This file tracks what each project is
responsible for and what actually exists so far; `.ai/PROJECT.md` has the full
rationale and the business rules this architecture exists to serve.

## Projects

```text
Raqam.Api ───────────────► Raqam.Application
    │                            ▲
    └────► Raqam.Infrastructure ─┘

Raqam.Application ───────► Raqam.Domain
Raqam.Infrastructure ────► Raqam.Application
Raqam.Infrastructure ────► Raqam.Domain
```

- **Raqam.Domain** — entities, enums, domain rules. No dependency on EF Core,
  HTTP, or UI. `Account`, `Category` and `Transaction` enforce their own rules
  in factory and update methods (`Create`, `Update`, `Archive`), so a bad row
  cannot be built whatever calls them. `Common/MoneyRules` holds the amount
  rule, and a broken rule throws `DomainException`.
- **Raqam.Application** — use cases, request/response contracts, validators,
  and persistence abstractions. Services are plain scoped classes
  (`AccountService`, `CategoryService`, `TransactionService`, `LedgerService`),
  no mediator library (D035). They depend on repository interfaces, `IUnitOfWork`,
  `ICurrentUser` and `TimeProvider`, never on EF Core.
- **Raqam.Infrastructure** — EF Core (`RaqamDbContext`), PostgreSQL via
  Npgsql, entity configurations, migrations, repositories, `UnitOfWork`, and
  Identity. Registered through `AddInfrastructure` in `DependencyInjection.cs`.
- **Raqam.Api** — composition root, controllers, middleware. Controllers are
  thin: they call a service and shape the HTTP response. Also registers
  exception handling, request validation, health checks, rate limiting, CSRF
  and OpenAPI.

Tests live beside `src/`: `Raqam.Domain.Tests` (no database) and
`Raqam.Api.Tests` (HTTP against the real local PostgreSQL).

## Cross-cutting pieces (M1)

- **Database access:** `RaqamDbContext` (Infrastructure), connection string
  from `ConnectionStrings:Default`, supplied locally via .NET user-secrets
  (D011) and in hosted environments via the `ConnectionStrings__Default`
  environment variable.
- **Error handling:** `GlobalExceptionHandler` (Api) converts any unhandled
  exception to a `ProblemDetails` response; the exception detail is included
  only in Development.
- **Validation:** FluentValidation, applied through a custom `ValidationFilter`
  action filter rather than an automatic-integration package (D013). It
  validates every action argument by its runtime type, including `[FromQuery]`
  records. Validators sit next to their contracts in Application.
- **Logging:** built-in console providers, single-line in Development, JSON
  lines once hosted (D014). No third-party logging package.
- **API documentation:** the built-in `Microsoft.AspNetCore.OpenApi` package
  (D012), Development only, served at `/openapi/v1.json`.
- **Health check:** `GET /health` (Api), including `DatabaseHealthCheck`,
  which calls `CanConnectAsync` against the real database.

## Cross-cutting pieces (M3)

- **Ledger-first balances (D006):** no balance is stored. A balance is the
  opening balance plus income, minus expense, plus transfers in, minus transfers
  out, from one aggregate SQL query with four conditional sums and an optional
  inclusive `asOf` date. `Transaction.SignedEffectOn` is the single definition
  of direction; the tests check the SQL against it.
- **Transaction shapes (D023):** one table, three shapes (income, expense,
  transfer). A transfer is a single row, so it can never be half-applied, and
  it is excluded from income/expense totals by construction.
- **Ownership (D026):** every record carries a `UserId`. Every repository query
  filters by `ICurrentUser.UserId`, and a request never carries a user id, so
  another user's record is simply "not found" (404, no existence leak). The
  database backs this with composite keys `(UserId, Id)` and composite foreign
  keys (D033), so a row cannot reference another user's account or category
  even if the application were wrong.
- **Optimistic concurrency (D027):** each entity maps PostgreSQL's `xmin` to a
  `uint Version`. An update must send the version it last saw; a stale one is
  rejected with 409, either by an explicit check or when `UnitOfWork` turns a
  `DbUpdateConcurrencyException` into `ConflictException`.
- **Error mapping:** `GlobalExceptionHandler` turns `DomainException` into 400,
  `NotFoundException` into 404 and `ConflictException` into 409, all as
  `ProblemDetails`; anything else is a 500.
- **Database constraints (D033):** check constraints for a positive amount,
  a valid type, and the shape of each transaction type; all foreign keys are
  `Restrict` (history is never cascaded away, D029); unique account names per
  user and unique category names per user, parent and type (`NULLS NOT DISTINCT`).
- **Listing (D036):** transaction filters, sort and paging are built in the
  repository and run in the database; search escapes `%` and `_` and uses a
  case-insensitive match. List responses are `{items, page, pageSize,
  totalCount, totalPages}`.
- **No negative balances (D049):** `BalanceGuard` (Application) refuses a create, edit or delete
  that would take an account below zero, and touches the account row so two simultaneous spends
  conflict instead of both passing. Only the current balance is checked, not each past day.
- **No future dates (D051):** `Transaction.Apply` refuses a date after UTC today plus one day.
- **Single transaction per request:** a transfer is one row; the only
  multi-record change is archiving a parent category together with its
  children, which is one `SaveChangesAsync` and so one database transaction.

## Budgets and dashboard (M5)

- **Budgets (D053):** one per user, month and category (`NULLS NOT DISTINCT`; a null category is the overall budget). Spent is
  computed from the ledger, never stored: expenses only, a subcategory counts toward its parent, transfers never count. Progress
  has three states: on track, near limit at 80% and limit reached at 100%; the percentage is truncated to 2 decimals so 80 really
  means 80%. There is no stored notification inbox: alerts are the status, shown on the budgets page and the dashboard.
  Endpoints: `GET /api/v1/budgets?year=&month=`, `POST`, `GET /{id}`, `PUT /{id}` (amount only, with the version), `DELETE /{id}`.
- **Dashboard (D054):** nothing is stored. `GET /api/v1/dashboard/summary?from=&to=` returns the period's income, expense, net and
  count, the same for the period of equal length just before it, and expense by top-level category (largest first).
  `GET /api/v1/dashboard/monthly?months=N&to=` returns one row per calendar month, zero-filled. Both reuse the transaction totals
  queries, so they match the transactions list for the same dates (a test compares them). The percentage change is left to the client.

## CSV imports (M6)

- **Staging (D056):** owner-scoped `ImportBatches`, `ImportRows` and
  `AccountImportMappings`. Upload stores raw cells and a file hash, not
  transactions or the original file itself. The batch progresses from Uploaded
  to Previewed to Confirmed, or can be Cancelled before confirmation.
- **Parsing (D057):** the domain CSV reader enforces UTF-8, 2 MB, 5,000 data
  rows, 50 columns and 2,000 characters per cell. The selected mapping supplies
  the header, exact date format, columns and signed or debit/credit amounts.
  Invalid dates and amounts are explained at row level.
- **Review (D058–D059):** mappings are saved by column name per account only
  on confirmation; possible duplicates against the ledger or earlier file
  rows are excluded by default. Category and inclusion choices are persisted
  in staging; remapping resets those choices.
- **Confirmation (D060):** approved rows pass the same domain rules as manual
  transactions. The final batch balance is checked once. All transactions,
  row links, mapping and batch status are saved together; a repeated confirm
  returns the original result. Cancelling deletes staged rows, not the summary.
- **Endpoints** under `/api/v1/imports`: `GET options`, `GET` (latest 100
  summaries), `POST` (multipart accountId and file), `GET {id}`, `GET {id}/rows`
  (status, needsCategory and pagination), `PUT {id}/mapping`,
  `PATCH {id}/rows`, `POST {id}/confirm`, `POST {id}/cancel`.
- **Frontend (D061):** `/imports` displays upload and history and
  `/imports/:id` resumes the durable batch. Column mapping previews the API's
  sample; review uses server counts, pagination and row updates, with bulk
  operations limited to selected rows on the current 50-row page. The shared
  API client supports FormData (browser supplies the boundary) and PATCH with
  the existing CSRF flow. Confirm invalidates transaction, account, budget and
  dashboard queries. No new dependencies.

## Recurring transactions (M7)

D062–D067: a recurring template is separate from the ledger and uses date-only
daily, weekly or monthly occurrences, with the original start date's day as the
monthly anchor (clamp to month-end in shorter months). The next unresolved date
and monotonic resolved watermark distinguish generated and explicitly skipped
occurrences. Today in Pakistan time is eligible for automatic generation; missed
dates require oldest-first owner review, and future dates are not posted.
Pausing preserves pending dates; cancellation leaves history unchanged.

- **Persistence:** `RecurringTransactions` has owner/account/category constraints,
  positive amounts, status/date constraints and xmin. Generated ledger entries
  carry an owner-scoped schedule FK and an immutable occurrence date, with a
  unique partial index (owner, schedule, occurrence date). The schedule advances
  only in the same save as the generated transaction. Deleting the transaction
  cannot rewind the already-resolved occurrence. The user’s 515/515 passing backend tests exercised the recurring schema,
  persistence and scheduler tests.
- **Generation:** uses the same transaction-domain and BalanceGuard rules as
  ordinary entries. The authenticated owner's review commands take the exact
  occurrence date and version; repeats return AlreadyResolved. The
  background worker uses a separate internal entry point with persisted owner
  candidates and only eligible active, due-today schedules.
- **API:** authenticated, CSRF-protected `/api/v1/recurring-transactions` list,
  create, detail, edit, pause/resume/cancel and generate/skip. List/detail reports
  due today or missed based on PKT plus a nullable live `blockedReason` on list
  and detail for due or missed active items. No public automatic-generation endpoint.
- **Worker:** opt-in `RecurringWorker` hosted service runs immediately, then
  waits 60 seconds after a completed sweep by default. It reads candidates in a
  query scope and uses a fresh scope/unit of work per occurrence, retrying a
  failed scan on the next interval and isolating per-item failures. No automatic
  backfill. Development launch profiles enable it; test hosts force it off;
  deployed hosts opt in only after migration.
- **Deployment:** an external permitted scheduled wake/check of the existing
  `GET /health` endpoint is planned. Health remains read-only; host compatibility
  and actual production execution require verification at deployment.
- **Frontend:** `features/recurring-transactions/` owns its list query, exact-date
  versioned commands, form, status and dashboard card. The authenticated shell
  polls every 30 seconds (visible tab) and refetches when focused. Changes in the
  last generated date invalidate actual ledger/summary/balance/budget queries;
  account/category/ledger/import mutations refresh eligibility. Upcoming and
  review reminders are separate from ledger amounts. Generated transactions are
  marked with a Recurring badge. Full notification inbox remains M9.
- **Verified:** user confirmed real-API browser walkthrough after 515 backend
  and 389 frontend passing tests. Independent visual/accessibility checks remain
  a follow-up; production wake/trigger reliability verification at M10.

## Savings goals and debts (M8)

D068–D070: a savings goal is a virtual allocation, not a withdrawal or an
expense. Goal progress derives from append-only positive contribution and
reversal events; a reversal refers to its original and may occur once. Meeting
or exceeding the target completes the goal; reversal/target edit can reopen
it. Archive retains read-only history. Transfers to a real savings account are
normal ledger transfers, never generated by a virtual contribution.

A debt is a receivable (lent) or liability (borrowed). The principal and every
repayment return a separate linked positive-amount single-account ledger
transaction from the domain factories: DebtLent and DebtRepaymentPaid subtract,
DebtBorrowed and DebtRepaymentReceived add. Repayments cannot exceed outstanding
and do not count as income/expense; outstanding derives from original minus
repayment history. Posted money terms and repayments are immutable; person,
optional due date and notes may be edited. Debt movements cannot be minted
through ordinary transaction commands or attached to imports/recurring sources.
History mutations increment the root revision to ensure subsequent EF/xmin
conflict detection, including on identical timestamps.

**Application and persistence:** owner-scoped savings and debt repositories
load complete history, with root xmin concurrency, scoped request uniqueness,
and unique debt principal/repayment ledger references. Savings operations
never use the ledger; debt actions save linked records together in a single
unit of work and use BalanceGuard for outgoing money. Both debt movement
directions mark the account version even on an identical timestamp; debt
cash changes cannot race past account archival. Equal history replays return
the same event with current aggregate state and `AlreadyRecorded`; different
payload reuse conflicts. An immutable digest of normalized original metadata
protects debt-create retry after edits. Balance adds debt in and subtracts debt
out; ordinary reports, budgets and CSV matching exclude all debt movements.
The existing list/detail transaction API exposes debt source IDs, while ordinary
mutation is blocked. Authenticated, CSRF-protected `/api/v1/savings-goals`
(list, detail, create, edit, archive, contributions, reversal) and
`/api/v1/debts` (list, detail, create, metadata edit, repayments) expose the
domain operations.

Migration `20261217131215_AddSavingsGoalsAndDebts` adds the four history/root
tables, owner-scoped FKs and uniqueness indexes, debt source fields and type
constraints. Downgrade refuses to discard existing debt/goal data. Migration
matches current EF model and offline change-tracking checks pass. The user
reported 392/392 domain tests and 185/185 API/real-database tests passed.

**Frontend:** `features/savings-goals/` and `features/debts/` own their API
contracts/query keys and list/detail routes. Goal progress, archived history and
debt outstanding/due/settled status come from the API. Savings history forms
and debt creation/repayment use a stable request identity and a frozen
normalized payload for retries of unconfirmed writes. A versioned conflict
requires closing the form and reviewing the latest record. Non-idempotent
goal creation is not retried on an ambiguous failure; review the records
before starting a new one. Only in-memory form state is retained (no private
financial drafts are stored locally). Shared cache invalidation leaves the
ledger alone after savings writes and refreshes balances, transaction lists,
dashboard, budget and recurring queries after cash-moving debt writes.
The dashboard summarizes virtual goal progress and outstanding lent and
borrowed balances separately, with due/overdue attention links. Existing
transaction/account history identifies and signs debt movements and can
navigate to the source debt from the transaction list. Real-API browser
acceptance remains pending.

## Reports and exports (M9 — CSV, XLSX, PDF)

`ReportService` groups ledger rows in SQL through the same scoped filter
builder as transaction history. Cash-flow buckets (day/week/month/year)
are filled and clipped to the selected inclusive period. Net is ordinary
income less expense; transfer and four debt movement totals are shown
separately. Virtual savings contributions never appear in ledger reports.
Category breakdown rolls up parent/children, account breakdown includes
archived accounts and budget performance calls existing monthly budget
math without summing overlapping overall and category plans.

Read-only routes: `/api/v1/reports/cash-flow`, `/monthly-summary`,
`/savings-trend`, `/category-breakdown`, `/account-breakdown` accept
`from`, `to`, optional `accountId`, `categoryId` and
`grouping=Daily|Weekly|Monthly|Yearly` (monthly routes always use Monthly).
`/api/v1/reports/budget-performance?year=2026&month=1` optionally filters
an exact category budget. Unknown or other-owner filters cannot expose data.

`/api/v1/exports/transactions?format=csv` uses existing transaction
filters/search/sort, excludes internal IDs, includes signed selected-account
change when `accountId` is supplied and rejects >10,000 matches.
`/api/v1/exports/report?type=cash-flow&format=csv&from=2026-01-01&to=2026-01-31`
accepts the report route names as types; budget performance uses year/month.
`ExportService` produces typed rows and `CsvExportWriter` handles ISO dates,
invariant decimal money, UTF-8 BOM, CRLF and formula-neutralized escaped
text. Auth and no-store apply to all downloads. Both export endpoints accept
`format=csv|xlsx|pdf` (CSV default). There is no migration.

- XLSX: `XlsxExportWriter` uses only .NET ZipArchive/XmlWriter for a bounded,
  single-sheet workbook (10,000 rows); frozen/filterable headings, numeric
  counts/dates/money, inline text only, no formula elements or external
  relationships. XML control and literal escape sequences are encoded.
  Dates before 1900 and money outside Excel's safe 15-digit two-decimal range
  are exact text instead of silently rounded.
- PDF: `PdfExportWriter` uses QuestPDF 2026.9.2 Community License, user
  confirmed eligibility (D075). Landscape A4/A3 tables, repeating headings,
  page numbers, date range or month context and a 1,000-row hard cap.
  Embedded Noto Naskh Arabic font (OFL 1.1, see renderer Fonts directory)
  augments Lato without relying on host fonts. No HTML or hyperlinks are
  interpreted. Unrenderable glyphs fail with a safe request error rather than
  returning a misleading file; CSV/XLSX preserve the full text. Native
  renderer and full integration verification require local package restore
  and a production Linux smoke test at M10.
The authenticated `/reports` page uses the shared dashboard period control
and server totals; the selected report alone is fetched. Budget filters are
monthly and separate from the ledger filters. Period rows are paginated
locally (30 per page); download includes all periods. The same report request
builds the GET and selected-format export query, and ledger/account/category/budget mutations
invalidate report queries. Downloads use the credentialed API client,
reject unexpected response types, preserve Blob bytes, use local fixed
filenames and release object URLs. The usual mutation-cache 401 handling
applies. Transactions, account history and budget pages share the download
action; no list pagination is passed to exports.

Notification persistence is subsequent work.

## Persistent in-app notifications (M9 — D077)

`NotificationService` evaluates current observed financial state using the
Pakistan calendar and existing owner-scoped budget, recurring, debt and savings
services. GET never creates alerts: the authenticated, CSRF-protected
`POST /api/v1/notifications/refresh` performs evaluation explicitly. It does
not post ledger transactions or backfill past states. Default alerts are
budget warning at 80%, limit at 100%, recurring due within three days, debt due
today or overdue, and savings at 50% and completion. The per-user settings
allow disabling alerts and adjusting warning/milestone thresholds (1–99%)
and lead times (0–30 days). Preference changes affect future alerts, not history.

`Notifications` stores owner-only immutable message snapshots and read
timestamps. Deterministic event keys plus a unique owner/key index and
parameterized `INSERT ... ON CONFLICT DO NOTHING` prevent duplicate delivery
across refreshes and concurrent requests. `NotificationPreferences` has one
row per owner; defaults are returned without an insert. The AddNotifications
migration adds both tables, checks and indexes, without modifying the ledger.

- `GET /api/v1/notifications?unreadOnly=false&page=1&pageSize=20` lists
  history with unread count; page size bounded to 100.
- `POST /api/v1/notifications/{id}/read` and `/read-all` mark owner-only
  notifications read idempotently.
- `GET` / `PUT /api/v1/notification-preferences` reads or replaces the complete
  preference profile. Writes require CSRF; all routes require authentication.

No push/email channel or background notification scheduler is introduced.
The authenticated shell owns one TanStack Query refresh observer (idempotent
POST at mount, refocus/reconnect and every 60 seconds while visible). A separate
page-size-one GET supplies both desktop/mobile bell counts. The inbox uses
owner-keyed queries, URL unread filter and page, server pagination (20 rows),
read-one/read-all mutations, and manual refresh sharing the same operation.
Successful relevant financial changes invalidate the refresh operation without
blocking the financial write; a completed refresh cancels older inbox GETs
and refetches active count/history queries. Preference changes save a complete
profile then request refresh; local numeric validation mirrors server ranges.
No cache key for one identity is reused by another. History links use the
Pakistan creation month for budgets, schedule listing for recurrence, and
related IDs for debt/savings detail; historical rows may no longer be current.

## Frontend (M4)

`frontend/raqam-web` is a single-page app: React 19, TypeScript, Vite, Tailwind CSS 4, Radix UI
primitives (D038). It only talks to the API; it holds no money rules of its own beyond guidance
(the server is the authority, D049/D051).

```text
src/
  components/ui/       Button, Input, FormField, Dialog, ConfirmDialog, DateField, Table, ...
  components/layout/   AppShell (sidebar, navbar), PageHeader, NotFound
  components/theme/    light / dark / system, persisted, applied before first paint
  features/<area>/     accounts, categories, transactions, dashboard, budgets, imports, auth, security:
                       each has its pages, dialogs, <area>-api.ts (TanStack Query hooks) and tests
  lib/                 api client, money, dates, query client
  test/                fetch mock and render helper used by every feature test
```

- **API access:** one client (`lib/api/client.ts`) adds the CSRF header, retries once on a stale
  token, and turns every failure into an `ApiError` with a kind (`validation`, `rule`, `conflict`,
  `unauthorized`, ...) whose message is safe to show. In development Vite proxies `/api` to the
  HTTPS API (D037).
- **Server state:** TanStack Query, 30 s stale time. After a change, the lists and balances it
  affects are invalidated (D046). Nothing is copied into component state.
- **URL is state:** transaction filters, sort and page live in the address, so a view can be
  reloaded or shared. The default view is this month so far (D050).
- **Forms:** react-hook-form with zod. Amounts are parsed from text, never rounded, at most 2
  decimals (`lib/money.ts`, D030). A 409 offers "load the latest" and saves against the new
  version; a duplicate name keeps what was typed (D045).
- **Guidance, not authority:** the transaction form shows "Available: Rs X" and blocks an amount
  above it, and the date picker stops at today; the server refuses the same things (D049, D051).
- **Public routes (D081):** `/` is the static project homepage with creator
  contact links and explicitly illustrative numbers. It and the global unknown-route
  page are outside the auth guard and the shell; neither requests authenticated or
  financial data. `/dashboard` is the authenticated dashboard and default post-login
  destination; protected deep links retain their original path and query after login.
  Other private routes keep their paths. The PWA manifest opens `/dashboard` with
  unchanged app ID and scope; the push worker still opens `/notifications`.
- **Sign-in and 2FA:** cookie session; the sign-in page handles the code and recovery-code steps,
  and `/security` turns two-step verification on and off (D043, D052).
- **Dashboard and budgets (M5, D053 to D055):** the dashboard shows a period filter (this month, last month, this year, custom;
  in the address), income, expense and net against the previous period, spending by category, income against expenses for the last
  6 months, and this month's budgets with alerts. Charts are plain HTML/CSS (no chart library); income and expense use blue and
  orange, chosen to stay apart for colour-blind readers, and every chart has a legend, tooltips and a table view. `/budgets` sets
  and tracks the monthly limits.
- **Quality:** pages have loading, empty and error states. M4–M5 were checked with axe-core and responsive widths (D048); the M6 browser accessibility and responsive checks remain open. Dialogs return focus to what opened them.
- **Tests:** Vitest and Testing Library with `fetch` replaced per test (D039). Run `npm test`.

## Why this split

The dependency direction keeps business rules (Domain, Application) free of
persistence and web-framework details, so the financial rules in spec §4 can
be unit-tested without a database and without HTTP. Infrastructure and Api
are the only projects allowed to know about EF Core or ASP.NET Core.

See `.ai/DECISIONS.md` for the reasoning behind each specific choice (D001
onward) and `.ai/ROADMAP.md` for what each milestone adds here.
