# TASKS.md — Archived milestone checklist (M6)

## M6 — CSV import

Source: spec §3.6, §6.2 (ImportBatches, ImportRows), §7.7, §11 Phase 6.
Goal: upload a bank statement CSV, map its columns, review the rows (invalid and possible-duplicate rows are explained),
pick categories, and confirm once so that only the approved rows become transactions; confirming again creates nothing.

Opened 2026-11-23 (session 8) after the user confirmed M4 and M5. Decisions D056 to D061 apply. The user verified the backend (453 tests). The current Mac shell can run frontend tests, lint and build; the user confirmed the real-API sample walkthrough on 2026-12-17.

### Part 0 — Decisions

- [x] Flow, staging, statuses (D056)
- [x] Reading the file: limits, encoding, delimiter, date and amount formats (D057)
- [x] Column mapping remembered per account (D058)
- [x] Review rules: duplicates, categories picked in review with bulk apply (D059)
- [x] Confirm: idempotent, all-or-nothing, balance checked once for the whole batch (D060)
- [x] Sample file: the user has none yet, so a made-up one covering both layouts (signed amount, and debit/credit columns) is
      used. The first real export may need small fixes to the mapping options.

### Part 1 — Reading the file (Domain)

Status: complete. The user ran `dotnet test tests/Raqam.Domain.Tests` on 2026-11-23: 205 of 205 passed.

- [x] `CsvReader` (limits, UTF-8 check, binary refusal, quotes, delimiter detection), `DateFormats`, `AmountParser`
- [x] Tests (`CsvReaderTests`, `DateFormatsTests`, `AmountParserTests`)

### Part 2 — Import model (Domain)

Status: complete. The user ran `dotnet test tests/Raqam.Domain.Tests` on 2026-11-23: 299 of 299 passed (94 new).

- [x] `ImportMapping` (header row, columns, date format, amount layout, sign flip, decimal mark) with `EnsureComplete`; `SavedMapping`
      (by header name, D058); `ImportHeader.Guess`
- [x] `ImportRowEvaluator`: one raw row plus a mapping gives date, amount, direction, description, reference, or the first problem in
      plain words. A `0.00` in the debit/credit column that does not apply counts as empty (a small refinement of D057)
- [x] `ImportBatch` (Uploaded, Previewed, Confirmed, Cancelled; counts; allowed moves), `ImportRow`, `ImportFingerprint`
- [x] Tests (`ImportRowEvaluatorTests`, `ImportMappingTests`, `ImportRowTests`, `ImportBatchTests`, `ImportFingerprintTests`)

### Part 3 — Application and Infrastructure

Status: complete, reported by the user ("everything is successful", 2026-11-23: build, domain tests, `AddImports` migration created and
applied, existing API tests). No output was pasted; the migration files `20261123124830_AddImports` exist on disk. The Application
service has no tests of its own yet: Part 4's API tests are its first check.

- [x] Domain: `AccountImportMapping`; `Transaction.ImportBatchId` and `AttachToImport` (tests: `AccountImportMappingTests`,
      `TransactionImportLinkTests`)
- [x] Application (`Imports/`): contracts, validators, `IImportRepository`, `ImportService` (upload, apply mapping, update rows,
      confirm, cancel, list, get, rows page, options); `ITransactionRepository.GetEntriesForDuplicateCheckAsync`
- [x] Infrastructure: `ImportBatchConfiguration`, `ImportRowConfiguration`, `AccountImportMappingConfiguration`, the transaction-to-batch
      foreign key, `ImportRepository`; registered in `DependencyInjection.cs` and `Program.cs`
- [x] Migration `AddImports` created and applied by the user

### Part 4 — API

Status: complete. The user ran `dotnet test` on 2026-11-30 and shared the summary: 453 of 453 passed, none skipped. No new package or
migration. `CsrfFilter` needed no change: it validates the `X-CSRF-TOKEN` header, multipart included (covered by a test).

- [x] `ImportsController`, route `api/v1/imports`: `GET options` (`ImportService.Options()`), `GET` (history), `POST` (multipart `file` and
      `accountId`, size limit a little above 2 MB, read the bytes into `ImportUpload`), `GET {id}`, `GET {id}/rows`, `PUT {id}/mapping`
      (body is `ImportMapping`), `PATCH {id}/rows`, `POST {id}/confirm`, `POST {id}/cancel`. Check how `CsrfFilter` treats multipart
- [x] Made-up sample files in `docs/samples/`: one with a signed amount column, one with debit and credit columns
- [x] API tests with the samples: invalid rows explained, duplicates flagged (in the file and against existing transactions), bulk
      category with a wrong-type category refused, confirm refused while a row has no category, balance rule (D060: a batch whose
      final balance stays above zero passes even if a withdrawal comes first), confirm twice creates nothing the second time, cancel
      deletes the rows, another user's batch is "not found", a non-CSV file and a non-UTF-8 file are refused

### Part 5 — Frontend

- [x] Upload, mapping, review (with bulk category apply), confirm, cancel, import history (D061)
- [x] Frontend automated tests (367/367 in 26 files, `npm test -- --maxWorkers=4`), lint and build; axe-core semantic checks of the four new main-content views passed in jsdom (colour contrast disabled)
- [ ] Follow-up, not a milestone blocker: independently run full browser axe (including colour contrast) and responsive checks at phone/desktop widths in both themes. Local sandbox blocked the browser; the user confirmed the functional sample walkthrough, not a separate accessibility audit.

### Part 6 — Verification and close-out

- [x] The user imports the sample files end to end in the browser and reports success (2026-12-17; user reported “yeah done move on”, no counts/results pasted)
- [x] README, `docs/architecture.md`, `DECISIONS.md` current; `PROGRESS.md` entry written
- [x] Close M6 in `ROADMAP.md` after user confirmation and previously passing backend/frontend tests

Browser walkthrough (use a disposable local account, not a real ledger):
1. Upload `docs/samples/signed-amounts.csv`. Choose header row 3, Date, Description,
   Reference and Amount; day/month/year, signed amounts, full-stop decimal. Expect
   4 valid, 1 possible duplicate, 3 invalid; 4 included by default.
2. Assign categories individually and in bulk; confirm only the four valid rows.
   Check the balance increased by Rs 137,299.50 from its starting value. Filter the
   Transactions / Dashboard pages to September 2025 (the sample dates).
3. Re-upload the same file and check the warning, saved mapping and duplicate
   exclusions. Cancel this staged batch and verify no extra transactions.
4. On a separate disposable account, try `docs/samples/debit-credit.csv`: header
   row 1, date layout day-month-name-year, Narration, Cheque No, Debit and Credit.
   Expect 3 valid and 2 invalid rows; net effect Rs 38,749.25 if all valid rows
   are confirmed. Check history, mobile and dark mode.

### Process reminders

- The device bridge has silently failed to apply pushes before. After every push, re-stage a file and read its content before
  telling the user to build.
- The device bridge can also upload a stale copy: a second push of a file written twice under the same name delivered the first
  version. Write each push under a new name, and read the file back from the device before reporting it done.
- Before editing any `.csproj`, `.sln`, tool manifest or `package.json` the user also changes, stage and read the live file first.
- Earlier sessions had no Mac shell. In session 10 the frontend commands ran locally; backend connectivity and browser verification remain unverified in the current sandbox.
