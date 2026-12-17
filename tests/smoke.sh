#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

docker compose -f "$ROOT/docker-compose.yml" config >/dev/null
bash "$ROOT/scripts/package.sh" --check >/dev/null
test -f "$ROOT/dist/VediSMM.Umbraco.1.3.0.source.zip" || find "$ROOT/dist" -name 'VediSMM.Umbraco.*.nupkg' -print -quit | grep -q .

printf 'Umbraco smoke checks passed.\n'
