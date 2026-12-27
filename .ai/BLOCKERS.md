# BLOCKERS.md — Open blockers and manual actions

Live list. Remove/close an item only once actually resolved and confirmed
by the user; note the resolution date instead of deleting history for
anything non-trivial.

## Open now

### B004 — AI workspace cannot restore NuGet packages or reach the Mac's shell

- **Type:** AI limitation.
- **What is blocked:** the AI building or testing anything that needs a NuGet
  package (EF Core, Npgsql, Identity, test frameworks) or a running PostgreSQL,
  which is all of M1 onward on the backend.
- **Why:** in sessions 1–2 the AI's cloud workspace could install the .NET SDK
  and npm packages but `api.nuget.org` was unreachable, and no shell on the
  developer's Mac was available (files could only be listed and copied).
- **Next action:** from M1, the user runs `dotnet` commands on the Mac and
  shares output, per the working agreement in `CONTEXT.md`.
- **Workaround:** the AI writes code and exact commands; the user builds and
  tests locally. Frontend work can still be built and linted by the AI.
- **Resolved when:** a session has a working shell on the Mac or NuGet access.
- **2026-12-17 update:** a shell on the Mac is now available in this session;
  npm build, lint and tests run locally against the existing dependencies.
  NuGet restore and PostgreSQL access were not checked. Listening on
  127.0.0.1 is denied by the sandbox and the isolated Chrome debugging pipe
  did not respond, so independent full-browser layout/contrast checks remain a follow-up. The user subsequently confirmed the real-API sample walkthrough and requested moving on (2026-12-17).
- **Session 12:** domain and domain-test projects compile with cached dependencies
  (`dotnet test --no-restore --disable-build-servers -p:UseSharedCompilation=false`).
  VSTest aborts on loopback bind (SocketException 13, permission denied); a
  temporary in-process harness invoked all 40 newly added recurrence cases and
  passed. The user ran the standard domain suite in session 13: 345 passed, zero failed/skipped. The user subsequently confirmed the full backend suite passed 509/509 in session 14, exercising the recurring schema. The user then confirmed the standard updated full backend suite in session 15: 515 passed, zero failed/skipped; scheduler and blocked-state tests verified.

- **2026-12-27:** user confirmed M8 walkthrough, commit present. M9 backend builds with cached packages; VSTest again aborted before test execution due to loopback bind permission denied. All 16 pure M9 cases passed direct invocation. User subsequently ran the local database/API suite: 210 passed, no failures or skips. User confirmed live reports/CSV walkthrough. Part 2: user locally restored QuestPDF and ran the full API suite: 238 passed (zero failed/skipped, 10 warnings). PDF/Excel browser walkthrough pending. Part 3 backend compiled with cached packages. EF migration scaffolded offline; VSTest loopback/real PostgreSQL remain user-side.

### B005 — Existing ASP.NET Core Identity security advisories

- **2026-12-27:** M9 Part 3 build reproduced NuGet audit warnings NU1902 and NU1903 for Microsoft.AspNetCore.Identity.EntityFrameworkCore / Microsoft.Extensions.Identity.Core 10.0.14 (GHSA-47j5-f64q-w7xc and GHSA-fq9x-gv3c-8fxr, moderate/high severity denial of service).
- **Action:** before production deployment patch affected Identity packages and the ASP.NET Core runtime to a supported fixed release; advisories list 10.0.16 as the fixed .NET 10 version. Verify actual package/runtime availability and rerun auth, rate limiting, and full suite. Do not suppress audit warnings or deploy vulnerable dependencies. M10 Part 1 pins directly referenced Microsoft Identity/EF Core/OpenAPI packages and EF tool/test host to 10.0.16 and sets the container runtime tag 10.0.16. Restore and actual fixed ASP.NET Core runtime verification remain blocked here (DNS and installed runtime 10.0.13); user must install/update and run full tests + audit.
- Session 31 update: user installed both patched shared runtimes 10.0.16; verified locally. SDK 10.0.402, EF tool 10.0.16. Session 32 user confirmed 701/701 solution tests and no vulnerable packages in all six project audits. Target host runtime, frontend regression and local migration confirmation remain.
- References: https://github.com/advisories/GHSA-47j5-f64q-w7xc and https://github.com/advisories/GHSA-fq9x-gv3c-8fxr.

## Upcoming manual actions (not blocking yet)

| Needed by | Action | Owner |
|---|---|---|
| M1 | Provide local PostgreSQL access (native or Podman) and credentials via `.env` | User |
| M2 | Decide auth transport (cookie vs JWT) and public registration | User, with AI analysis |
| M2 | Enroll an authenticator app; confirm TOTP and recovery codes work | User |
| M6 | Provide a representative, sanitized sample bank CSV | User |
| M10 | Install/update supported fixed .NET 10 runtime/SDK, restore, audit, tests and native publish smoke; M9 user acceptance confirmed 269 API/446 frontend tests | User |
| M10 | Configure and verify reliable production scheduled trigger | User, with AI analysis |
| M10 | Confirm QuestPDF native rendering on selected native host and continued Community License eligibility | User, with AI analysis |
| M10 | Approve no-card free native host/DB, create projects; set secrets and same-origin environment variables | User |
| M10 | Configure backups and perform the restore test | User |
| M10 | Review provider pricing and free-tier limits | User |

### B006 — Free native hosting availability

- User requires no Docker, zero cost or verification charge, no card.
- Render lacks native .NET; MonsterASP.NET Free advertises no card and native .NET 10 but sleeps after 30 minutes. Neon Free advertises no card.
- User confirmed both accounts created; verify actual Free plans/terms/quotas, patched host runtimes, platform TLS (free support activation), outbound
  push and database connections, export memory, backup/restore before real data.
- Neon current Free compute allowance is 100 CU-hours per project/month;
  a 0.25-CU compute kept active continuously for 30 days would use 180.
  Avoid frequent background queries that prevent scale-to-zero.
- Conditional candidate: Cloudflare Workers Free cron for actual
  authenticated one-shot tasks only, pending owner/provider confirmation;
  no public scheduler bypass or synthetic health pings.
- Continuous background delivery is not guaranteed; no artificial keepalive or
  paid upgrade. Production workers default disabled. Owner must accept
  best-effort delivery or approve a truly free reliable scheduler/host.
- User confirmed all 309 API tests passed, including certificate restart.
  Actual database-backed persistence across hosting restart/restore is pending.
- Portable native ZIP and offline release SQL are prepared; locally verified both 10.0.16 runtimes. Verify actual target host runtime and native startup. Standard EF tooling stalled in sandbox; offline schema regenerated identically on patched runtime.

### B007 — First hosted launch failed with IIS 500.30 (resolved)

- 2026-12-27: user supplied screenshots of 500.30 at root, /health and
  /health/live. No specific startup exception provided yet.
- Follow-up: IIS event reports failed to load coreclr, CLR worker thread
  exited prematurely. Generic wrapper, not a confirmed cause. Verified
  packaged API assembly IL-only, neither x86-required nor x86-preferred;
  framework requirements both 10.0.16. Obtain stdout first; if empty,
  verify x64 hosting / both installed shared runtimes with provider.
- Session 36: stdout now identifies KeyProtection.Configure rejecting the
  PFX (usable valid RSA certificate with private key required). Runtime
  guard and earlier config parsing completed. Exact certificate failure
  still unknown because exceptions are deliberately sanitized. Verify local
  PFX export password, Base64 byte-for-byte/copy order, cert validity and
  RSA private key. No key rotation or migration changes.
- Session 37: user confirmed saved Base64 and password match original PFX.
  Added credential-safe diagnostic and optional split-value fallback,
  compiled and verified 29 isolated checks. DLL-only hotfix ready; owner
  applies and sends new sanitized exception. No key rotation or DB changes.
- Session 38: actual hosted import reports HRESULT 0x80070002 with 3419
  decoded bytes, exactly matching the local file. Provider documentation
  recommends MachineKeySet | EphemeralKeySet on Windows shared hosting
  because Free has no loaded user profile. Implemented this Windows-only
  flag change; host verification pending, preserve existing key/DB.
- Resolved session 39: user uploaded fix and restarted; both health endpoints
  returned Healthy and login succeeded. Remaining restart/session and
  export/worker/restore acceptance tracked in TASKS.md.
- Owner checks Logs → Event logs → Application Error, or briefly enables
  ASP.NET Core debug logging and restarts; returns redacted exception message
  plus relevant stack frames. Turn off debug logging immediately afterward.
- Do not change Production environment, TLS, runtime floor, certificate,
  bootstrap gating or rerun migrations without evidence. No real data.

## Known bugs

None known as of M3 closing (2026-11-11).

## Resolved

### B001 — Earlier `ExpenseTracker` work not located or inspected

- **Resolved:** 2026-11-10 (session 2), user-confirmed.
- **What was done:** the user stated there is nothing to migrate and asked to
  scaffold from scratch. No `ExpenseTracker` directory was inspected by the AI.
- **Context:** spec §14 required inspecting any earlier `ExpenseTracker` setup
  before creating the Raqam structure.

### B002 — Local toolchain versions unverified

- **Resolved:** 2026-11-10 (session 3), user-confirmed.
- **What was done:** the user ran the M0 checks on the Mac and reported
  "everything is good". The exact tool versions and command output were not
  shared, so the versions in the specification remain the only record.
- **Context:** the skeleton was generated with .NET SDK 10.0.114 on Linux; the
  Mac was reported to have 10.0.402.

### B003 — Git repository and GitHub remote state unknown

- **Resolved:** 2026-11-10 (session 3), user-confirmed.
- **What was done:** the user initialized Git and pushed to GitHub. A `.git`
  directory is present in the project folder. The remote URL is not recorded
  here.
