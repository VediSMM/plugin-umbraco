#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
DIST_DIR="$ROOT/dist"
PROJECT="$ROOT/src/VediSMM.Umbraco/VediSMM.Umbraco.csproj"
SOURCE_ZIP="$DIST_DIR/VediSMM.Umbraco.1.0.0.source.zip"

required_files=(
  "src/VediSMM.Umbraco/VediSMM.Umbraco.csproj"
  "src/VediSMM.Umbraco/App_Plugins/VediSMM/package.manifest"
  "docs/en/guide.md"
  "docs/ru/guide.md"
  "marketplace/en/listing.md"
  "marketplace/ru/listing.md"
  "docker-compose.yml"
  "tests/fake-api/router.php"
  "tests/smoke.sh"
  ".github/workflows/ci.yml"
)

fail() {
  printf 'package check failed: %s\n' "$1" >&2
  exit 1
}

for file in "${required_files[@]}"; do
  [[ -f "$ROOT/$file" ]] || fail "missing $file"
done

grep -q 'Umbraco Marketplace' "$ROOT/docs/en/guide.md" || fail "English guide misses marketplace link"
grep -q 'VediSMM account' "$ROOT/marketplace/en/listing.md" || fail "listing misses external account disclosure"
grep -q '<PackageId>VediSMM.Umbraco</PackageId>' "$PROJECT" || fail "NuGet PackageId missing"

mkdir -p "$DIST_DIR"

if command -v dotnet >/dev/null 2>&1; then
  dotnet pack "$PROJECT" --configuration Release --output "$DIST_DIR"
else
  command -v zip >/dev/null 2>&1 || fail "zip command is required when dotnet is unavailable"
  printf 'dotnet not found; building source verification artifact instead of .nupkg\n' >&2
  rm -f "$SOURCE_ZIP"
  (
    cd "$ROOT"
    zip -qr "$SOURCE_ZIP" src docs marketplace README.md README.ru.md LICENSE
  )
fi

if [[ -f "$SOURCE_ZIP" ]]; then
  entries="$(zipinfo -1 "$SOURCE_ZIP")"
  [[ "$entries" == *"src/VediSMM.Umbraco/VediSMM.Umbraco.csproj"* ]] || fail "source artifact misses csproj"
  [[ "$entries" == *"src/VediSMM.Umbraco/App_Plugins/VediSMM/package.manifest"* ]] || fail "source artifact misses package manifest"
fi

printf 'Built Umbraco package artifact in %s\n' "$DIST_DIR"
