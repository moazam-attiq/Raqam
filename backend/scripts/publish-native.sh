#!/usr/bin/env bash
# Creates a portable framework-dependent ASP.NET Core publish folder and ZIP.
# Nothing is deployed and no credentials are generated or copied.
set -euo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
output="$root/dist/raqam-native"
archive="$root/dist/raqam-native.zip"
reuse=()
case "${1:-}" in
  "") ;;
  --reuse-restored) reuse=(--no-restore -m:1 -p:UseSharedCompilation=false -nodeReuse:false) ;;
  *) echo "Usage: bash backend/scripts/publish-native.sh [--reuse-restored]" >&2; exit 1 ;;
esac
cd "$root/frontend/raqam-web"
if [[ "${1:-}" != "--reuse-restored" ]]; then npm ci; fi
VITE_API_BASE_URL=/api/v1 npm run build
cd "$root/backend"
mkdir -p "$root/dist"
stage="$(mktemp -d "$root/dist/raqam-native.XXXXXX")"
stagezip="$stage.zip"
trap 'rm -rf "$stage" "$stagezip"' EXIT
# DLL-only portable output includes the platform-specific native library assets.
# Workstation GC reduces baseline overhead for a small shared host, but actual
# memory is still a hosted acceptance test. Don't include debug symbols.
dotnet publish src/Raqam.Api -c Release --self-contained false -o "$stage" \
  -p:UseAppHost=false -p:RuntimeFrameworkVersion=10.0.16 \
  -p:ServerGarbageCollection=false -p:DebugSymbols=false -p:DebugType=None \
  ${reuse[@]+"${reuse[@]}"}
rm -f "$stage/appsettings.Development.json"
find "$stage" -type f -name '*.pdb' -delete
mkdir -p "$stage/wwwroot"
cp -R "$root/frontend/raqam-web/dist/." "$stage/wwwroot/"
node "$root/backend/scripts/verify-native-publish.mjs" "$stage"
(cd "$stage" && zip -q -r "$stagezip" .)
unzip -tq "$stagezip" >/dev/null
# Replace only the generated output after validation, never the user's source.
rm -rf "$output"
mv "$stage" "$output"
mv -f "$stagezip" "$archive"
trap - EXIT
printf 'Native publish folder: %s\nNative publish ZIP: %s\n' "$output" "$archive"
du -sh "$output" "$archive"
printf 'No deployment was performed. Production startup still requires both shared runtimes at 10.0.16 or newer .NET 10 patch.\n'
