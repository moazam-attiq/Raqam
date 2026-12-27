# Raqam native production deployment runbook (M10)

Status: test deployment running (user-confirmed health endpoints Healthy and login working after Windows certificate fix). Owner subsequently confirmed cleanup, restart/session, TOTP and dummy finance/export smoke steps all work; worker enablement and backup/restore remain. User confirmed 701/701 backend solution tests and no known vulnerable packages across all six projects in the NuGet audit. Real closed-tab Web Push verified locally; both provider accounts created/configured, user reports ten hosted EF migrations applied and public site https://raqam.runasp.net/. Independent network access remains blocked, but owner confirmed both health endpoints and login on the HTTPS site after the Windows certificate fix. Native Release ZIP and idempotent release SQL generated
offline; no database or provider has been modified. The owner performs provider setup, secrets, deployment,
migrations and backup/restore. **Hard constraints: no Docker, zero charges
(including verification), no card/payment method, no purchased domain or
auto-converting trial. Stop if a service requests payment details.**

## 0. Manual GitHub Actions releases

For routine releases after initial host setup, follow [the manual production release guide](production-release.md). The owner triggers the workflow from `main`; pushes alone do not deploy, and production migrations remain manual.

## 1. Security patch and local validation

Microsoft's [GHSA-47j5-f64q-w7xc](https://github.com/advisories/GHSA-47j5-f64q-w7xc) and [GHSA-fq9x-gv3c-8fxr](https://github.com/advisories/GHSA-fq9x-gv3c-8fxr) advisories identify .NET 10.0.16 as the fixed release for the affected ASP.NET Identity packages/runtime. Aligned project references and tool manifest are set to 10.0.16. Production startup checks both the .NET and ASP.NET Core shared runtimes. Keep supported monthly patches current; a newer supported .NET 10 patch is also suitable. **Do not use a vulnerable shared runtime**, even if the NuGet packages are updated. Install/update the compatible SDK/runtime through the [official .NET download](https://dotnet.microsoft.com/download/dotnet/10.0), not via an unattended repository script.

From `backend/`:

```sh
dotnet --list-runtimes
dotnet restore Raqam.sln
dotnet tool restore --tool-manifest dotnet-tools.json
dotnet ef database update --project src/Raqam.Infrastructure --startup-project src/Raqam.Api
dotnet test Raqam.sln --no-restore
dotnet list Raqam.sln package --vulnerable --include-transitive
```

Check that the installed ASP.NET Core and .NET 10 runtimes are a supported fixed patch and the package audit is clean. The AddDataProtectionKeys migration creates the protected key ring table without modifying existing financial data or subscriptions. User restored the patched packages and passed all 309 API tests including the new security checks. Both local shared runtimes are now verified at 10.0.16. User confirmed full backend regression (701/701) and clean NuGet audit. Explicit local migration confirmation and frontend regression remain pending. Stop the API before updating the intended local development database. Never point tests at production.

## 2. Native publish — no Docker

From the repository root after updating the SDK/runtime:

    bash backend/scripts/publish-native.sh
    bash backend/scripts/generate-release-schema.sh

Artifacts:

- `dist/raqam-native/`: portable DLL-only framework-dependent Release output,
  compiled same-origin React SPA under wwwroot and native IIS web.config.
- `dist/raqam-native.zip`: archive of the publish folder contents, with
  required runtimes, native PDF, static assets, known secret/configuration
  exclusions and ZIP integrity checked automatically.
- `dist/raqam-release-schema.sql`: idempotent schema-only PostgreSQL
  migration script, kept separate from the web upload.

Node is a build-time dependency only. These commands perform no deployment
or database migration. No Docker is required. For a local offline check with
already-restored dependencies use `bash backend/scripts/publish-native.sh --reuse-restored`.
The ZIP was built and verified (43 MiB); SQL was generated offline from
the verified Release migration assembly (47 KiB), originally because the
standard EF command required the patched shared runtime. After the runtime
update, offline EF regeneration matched the SQL byte-for-byte; the standard
EF command stalled in the sandbox. The owner can rerun it locally.
Review the generated output before upload; no secrets or SQL in the web ZIP.
The publish requires both .NET and ASP.NET Core 10.0.16 or later supported
10.0 patch at the host. Workstation GC is used to reduce baseline memory;
actual memory fit, native PDF/XLSX, and rendering remain host smoke tests.

Combined hosting on one free HTTPS subdomain avoids third-party cookie
blocking, cross-origin API requests and a paid domain. The existing Vercel
frontend config is optional, not an approved split production topology.
A separate frontend would require a verified authorized same-origin proxy.

## 3. Hosting candidates (zero cost, owner approval required)

- [Render native runtimes](https://render.com/docs/native-runtimes) do not
  include .NET; official .NET guidance uses Docker. Its [free services](https://render.com/docs/free)
  also sleep after 15 minutes without traffic. Not our current native target.
- [MonsterASP.NET](https://www.monsterasp.net/ASP.NET-Freehosting/) advertises
  free native .NET 10 hosting, HTTPS subdomains and no card.
  [Signup](https://help.monsterasp.net/getting-started/first-steps/create-account)
  describes email and human verification only. However, [Free idle timeout](https://help.monsterasp.net/websites/configuration/always-running)
  is 30 minutes and AlwaysRunning is not available on Free. Candidate only.
  The advertised Free plan has 256 MB memory and 5 GB shared storage;
  verify actual quotas and runtime in the control panel. Native ZIP upload
  is documented in the provider's deployment help. Confirm actual patched
  shared runtimes, memory, acceptable terms/privacy, outbound HTTPS/Web
  Push and PostgreSQL connectivity, private environment settings, and free
  signup from Pakistan. No paid upgrade. Prepare only an isolated empty
  test website/database until all checks pass. Configure private settings
  before starting the uploaded application; upload/extract the ZIP contents
  to the site's application root, not the nested wwwroot static directory.
  The release SQL is not a website file.
- [Neon Free](https://neon.com/pricing) advertises no card; enforce free
  usage limits and confirm TLS connectivity from the host. A host-provided
  free PostgreSQL alternative must meet the same TLS and backup requirements.
- [Vercel Hobby](https://vercel.com/docs/plans/hobby) is free for personal
  projects but unnecessary with the combined native publish. If the owner
  chooses it, first verify split deployment, cookie/CSRF/forwarding behavior
  and signup without billing details.

A sleeping backend **cannot run background workers while stopped**. No
guaranteed overnight notifications or recurring execution on an idle free host.
Keep workers off by default; enable only after verifying permitted background
work, quotas and owner's acceptance of best-effort delivery while the host runs.
No artificial keepalive requests, public unauthenticated scheduler, paid plan
or card-based verification. Reliable continuous execution needs an established
compatible host/scheduler; none approved yet. Polling can consume free DB quotas.

### 3.1. Owner portal setup (isolated smoke only)

1. MonsterASP.NET: Dashboard → New website, Free plan, free subdomain,
   Europe, My own application. Under Scripting select modern .NET and
   Integrated pipeline, **64-bit** to support the packaged Windows x64
   QuestPDF native library. Verify host runtimes >= 10.0.16. Free HTTPS
   requires support activation for a nonempty site: upload a truthful,
   non-sensitive static staging notice in the website root, request free
   HTTPS activation, verify the certificate, then enable HTTPS redirect.
   No secrets or application login before valid HTTPS.
   [Create site](https://help.monsterasp.net/getting-started/first-steps/create-first-website)
   · [Scripting](https://help.monsterasp.net/websites/configuration/scripting)
   · [Free HTTPS](https://help.monsterasp.net/domains-https/https/lets-encrypt).
2. Neon: New Project, isolated `raqam-smoke`, nearest available EU region to
   host, Postgres only, default branch/database/role, Free. In SQL Editor
   select the fresh database, inspect and paste the generated
   `dist/raqam-release-schema.sql`, run once and verify ten rows in
   `"__EFMigrationsHistory"`. Leave local/real data untouched.
3. Neon Connect: disable Connection pooling, select correct branch/database
   and role. Raqam uses session-level advisory locks in seeder and push
   worker, so the **direct** endpoint (no `-pooler` suffix) is mandatory.
   Use Npgsql connection format with `SSL Mode=VerifyFull` and optionally
   `Channel Binding=Require` as supported; never weaken TLS. Do not publish
   or share the URI or credentials. [Neon pooling guidance](https://neon.com/docs/connect/connection-pooling).
4. After HTTPS is valid and the schema is present, privately configure
   Scripting → Environment variables before app upload. Use the following
   section for required configuration. Then upload the ZIP in Files and
   extract into the hosting application root `/wwwroot` (the ZIP has its own
   nested `wwwroot` static folder). Remove only the temporary staging notice
   afterward. No SQL, source, secrets or certificate in the website archive.

## 4. Production security and acceptance

Configure these via the provider's private environment settings, never in
the repository/frontend/publish output:

| Setting | Requirement |
|---|---|
| ASPNETCORE_ENVIRONMENT | Production |
| Hosting__PublicOrigin | https://raqam.runasp.net (exact origin, no trailing slash/path) |
| AllowedHosts | raqam.runasp.net (exact host, no wildcard) |
| ConnectionStrings__Default | Npgsql keyword format, direct Neon endpoint (not pooler), SSL Mode=VerifyFull; Channel Binding=Require |
| DataProtection__Storage | Database |
| DataProtection__ApplicationName | Raqam-Smoke (stable isolated test environment; different name/cert for actual production) |
| DataProtection__CertificateBase64 | Private base64-encoded PKCS#12/PFX OR CertificatePath |
| DataProtection__CertificatePassword | Private PFX password |
| Hosting__TrustedProxies__0 | Exact verified immediate peer IP only if additional forwarding needed |
| SeedUser__BootstrapEnabled | true only for initial owner creation, then false |
| SeedUser__Email / SeedUser__Password | Initial owner credentials; remove password after setup |
| RecurringWorker__Enabled / WebPush__WorkerEnabled | false until policy/availability verified |

Leave CORS origins empty in production. The host must terminate HTTPS using
a trusted certificate. The app rejects insecure requests, uses Secure,
HttpOnly, host-only SameSite=Lax cookies and rejects foreign-origin unsafe
browser requests including login/2FA. Existing CSRF checks remain mandatory.
Production rate limit is 5 login/2FA attempts per minute per effective IP and
Identity lockout remains persistent. Verify actual IP handling; IIS integration
may already forward the peer/scheme. Never trust arbitrary forwarded headers.
API/health responses are no-store; CSP, no-referrer, frame denial, MIME
protection and HSTS are set. OpenAPI remains development-only; production seed
requires explicit bootstrap for an empty owner database.

Generate a **separate RSA certificate for Data Protection key encryption**;
not a public TLS certificate, no purchase necessary. In a private directory
outside the repository, generate a self-signed PFX using local trusted tools.
For example (OpenSSL prompts for passwords; do not put them in shell history):

    umask 077
    openssl req -x509 -newkey rsa:3072 -keyout raqam-protection.key -out raqam-protection.crt -days 3650 -subj '/CN=Raqam Data Protection'
    openssl pkcs12 -export -inkey raqam-protection.key -in raqam-protection.crt -out raqam-protection.pfx

Use CertificatePath if the host supports a private mounted certificate file,
or encode the PFX as base64 in CertificateBase64 using the private settings.
If a hosting configuration field genuinely truncates long values, use the
optional numbered source `DataProtection__CertificateBase64Parts__0`,
`__1`, etc., with consecutive 1500-character pieces of the same PFX.
Remove the original CertificateBase64 variable first; do not use both.
From the repository root on macOS:
```sh
node backend/scripts/copy-certificate-part.mjs "$HOME/.raqam-secrets/smoke/raqam-protection.pfx" count
node backend/scripts/copy-certificate-part.mjs "$HOME/.raqam-secrets/smoke/raqam-protection.pfx" 0
```
Create the part's exact variable name in the portal before running each
clipboard command; paste directly into that value, then repeat for every
index up to the reported count minus one. No secret is printed. Use the
same export password. Do not switch to chunks unless needed.
Treat both the file and base64 text as secrets. Keep the PFX/password offline
and separate from the database backups; use distinct environments and certs.
ASP.NET Data Protection encrypts XML before the EF repository stores it in
PostgreSQL, avoiding a paid persistent disk. Unencrypted key records are
refused. Production startup requires the database key store and a valid cert.
Do not rotate/delete certs or key rings casually; sessions and push credentials
may become unreadable. Plan decryption-key rotation and backup recovery first.

Apply the reviewed idempotent release SQL from a patched workstation as
a controlled operator step, using a private verified TLS connection to an
isolated disposable database first. Alternatively use EF tooling with an
explicit development tooling environment and verified connection override.
Back up first; never run tests against hosted production. No automatic
migration on web app startup. Use a distinct environment application name
(e.g. Raqam-Smoke) and certificate for the disposable deployment. After initial owner creation remove the seed
password and email and set bootstrap flag false. Restart with the same
DataProtection settings; a signed-in test session should survive restart.
Confirm the key table has at least one row without exposing XML. Verify
/health/live and /health first, then check the public homepage at `/`.
Open `/dashboard` in a signed-out browser to confirm it redirects to
`/sign-in`; sign in and verify it returns to the dashboard. Open a nonexistent
frontend address and verify the public not-found page. Test only dummy
financial data. Public homepage and 404 navigation require no database/API
requests from the frontend. The existing native SPA fallback serves these
routes; no new backend configuration or migration is required.

Remaining acceptance:
- Local runtime patch, backend regression and dependency audit confirmed; frontend regression and explicit local migration confirmation pending.
- Isolated native HTTPS deployment smoke, official patched shared runtimes,
  actual auth/TOTP/CSRF, trusted peer rate limit, exact hosts, secure cookies,
  native PDF/XLSX and memory. Verify key protection across real process restart.
- /health/live is generic liveness without a DB query; /health is readiness
  with only generic health result. Unknown API paths and missing static assets
  must not return SPA HTML. Verify service worker MIME.
- Owner checks free signup without any payment details, limits, backups,
  secure restore on separate database, certificate recovery and no exposed
  real data. Never configure paid infra or charge verification.

### First launch failure (IIS 500.30)

If root, /health and /health/live all return 500.30, the app has not
started. Do not change environment to Development or weaken any security
gate. In MonsterASP.NET Websites → website → Logs → Event logs, open the
most recent Application Error. If truncated, enable ASP.NET Core debug
logging, use Restart application & reload log, capture the exception, then
disable logging immediately and remove any diagnostic logs via control
panel if applicable. Share only sanitized exception text and relevant
stack frames; no password, connection string, certificate or key.
For HRESULT 0x80070002 with the expected PFX byte count and verified
password, MonsterASP.NET's shared Windows servers do not load a user
profile on Free. Raqam now uses the provider-recommended combination
`MachineKeySet | EphemeralKeySet` on Windows, not persistent machine keys.
macOS and Linux flags are unchanged. The owner applies the DLL-only
`dist/raqam-windows-certificate-fix.zip` to the website application root,
overwriting only Raqam.Api.dll and restarting. Existing PFX, password,
private settings and database remain unchanged. If it still fails, request
the precise HRESULT and verify the provider-supported private certificate
file path (never upload a PFX to the public root). Do not upgrade the Free
plan or enable user profiles just to load keys.
[Provider certificate guidance](https://help.monsterasp.net/websites/configuration/data-protection-keys).

Root cause must be identified before migration changes. If the original
PFX error persists despite matching saved Base64 and password, deploy
the DLL-only `dist/raqam-certificate-hotfix.zip` (only Raqam.Api.dll)
to the same host application root, overwrite and restart. Keep existing
configuration untouched. Read the new diagnostic (stage, HRESULT and
decoded bytes only; never share secrets), compare decoded bytes with
`wc -c < "$HOME/.raqam-secrets/smoke/raqam-protection.pfx"`. No new key
or migrations; disable debug afterward.
[Host troubleshooting guide](https://help.monsterasp.net/troubleshooting/common-errors/http-500-30).

## 5. Web Push opt-in

User approved the optional Web Push channel and confirmed successful live closed-tab delivery locally. No automatic browser permission
prompt, no financial details in the push payload, no external delivery until
the server is explicitly configured and the user opts in. Portal close does
not revoke permission. Signing out attempts to revoke the current browser
subscription both locally and on the server; already queued/presented OS
notifications cannot be recalled. In-app alerts continue independently.

### Local acceptance

First install the supported patched .NET 10 SDK and ASP.NET Core/.NET runtime
(10.0.16 or later supported .NET 10 patch). Stop the running API/worker and
verify the development database connection (never use production); then from `backend/`:

```sh
dotnet --list-runtimes
dotnet restore
dotnet tool restore
dotnet ef database update --project src/Raqam.Infrastructure --startup-project src/Raqam.Api
dotnet test tests/Raqam.Domain.Tests
dotnet test tests/Raqam.Api.Tests
```

Use your real contact address in place of the example. Generate a key pair
**once per environment** and keep it private; this command merges the generated
JSON into your existing ASP.NET development user secrets via stdin. Do not
regenerate keys on each run (it would invalidate existing subscriptions).

```sh
node scripts/generate-web-push-keys.mjs 'mailto:YOUR_EMAIL@example.com' | dotnet user-secrets set --project src/Raqam.Api
```

Start the API and frontend normally. In a supported browser at localhost or
HTTPS, open Notification preferences and click Enable on this device.
Accept the OS/browser permission prompt. To verify closed-tab delivery, set
up a new upcoming recurring transaction/debt reminder or a budget threshold
that has not already fired, leave the API running, close the Raqam tab, and
wait for the background sweep (default 60 seconds; plus provider delay).
Choose a condition that becomes eligible after closing, rather than an
already-existing inbox notice. Test using a disposable local account/database.
Clicking the generic notification opens /notifications. Disable on this
device and verify no new delivery; test sign-out and re-enable after sign-in.
Historical/read notifications are not replayed. Test on each target browser;
mobile/iOS Home Screen behavior and OS background settings need real-device
acceptance. A fully exited browser, offline device, OS Focus settings, provider
limits, or sleeping server can delay/prevent delivery.

### Hosted configuration

Set WebPush__Enabled and WebPush__WorkerEnabled to true only after verifying host policy and accepting best-effort delivery; free idle hosts cannot provide continuous worker delivery.
Set WebPush__PublicKey, WebPush__PrivateKey, WebPush__Subject with the production
environment's stable key pair and contact. Optional interval:
WebPush__IntervalSeconds (30–3600, default 60). VAPID private key must never
enter frontend config or repository. Production activation requires
DataProtection__Storage=Database, a stable environment-specific DataProtection__ApplicationName and a privately configured PKCS#12 certificate (CertificateBase64 or CertificatePath), with its password.
No keys/certificate are generated or uploaded by the app. Preserve both rings
and certificate securely across restarts and backups, separate by environment.
Apply the new database migration before startup. Configure the native HTTPS site's service worker and manifest static assets; verify they return their
proper MIME types, not the SPA HTML fallback. Confirm production provider
allowlist matches actual browsers before release. Delivery is best effort,
bounded to five attempts and recent unread alerts; push providers may deliver
duplicates after ambiguous send failures (the service worker uses stable
notification tags). No financial information is sent in the notification.
