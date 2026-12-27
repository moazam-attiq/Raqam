#!/usr/bin/env bash
# Generates schema-only, idempotent PostgreSQL SQL. Never contacts a real database.
# Applying it to any database is a separate, explicit owner action.
set -euo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
out="$root/dist/raqam-release-schema.sql"
mkdir -p "$root/dist"
stage="$(mktemp "$root/dist/raqam-schema.XXXXXX")"
trap 'rm -f "$stage"' EXIT
cd "$root/backend"
# An intentionally unreachable dummy connection keeps EF design-time services
# independent of the owner's actual connection or dev secrets.
ASPNETCORE_ENVIRONMENT=Development DOTNET_ENVIRONMENT=Development \
  ConnectionStrings__Default='Host=127.0.0.1;Port=1;Database=raqam_schema_only;Username=offline;Password=offline;Timeout=1' \
  DataProtection__Storage=Default DataProtection__CertificatePath='' DataProtection__CertificateBase64='' \
  DataProtection__KeysPath='' WebPush__Enabled=false WebPush__WorkerEnabled=false RecurringWorker__Enabled=false \
  SeedUser__BootstrapEnabled=false SeedUser__Email='' SeedUser__Password='' \
  dotnet ef migrations script --idempotent --no-build --configuration Release \
    --project src/Raqam.Infrastructure --startup-project src/Raqam.Api -o "$stage"
# Sanity check that the release contains the initial and newest schema.
grep -q '__EFMigrationsHistory' "$stage"
grep -q 'PushSubscriptions' "$stage"
grep -q 'DataProtectionKeys' "$stage"
mv -f "$stage" "$out"
trap - EXIT
printf 'Schema-only release script (not applied): %s\n' "$out"
