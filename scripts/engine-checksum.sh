#!/usr/bin/env bash
# Computes the SHA-256 checksum of engine/GmlEdge.Core (constitution, principle III).
# Method: sha256sum of every file (paths sorted, relative to the folder, bin/ and obj/
# excluded), then sha256 of that list.
# Usage: scripts/engine-checksum.sh          -> prints the checksum
#        scripts/engine-checksum.sh --check  -> compares with engine/VERSION.md, exit 1 if different
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
dir="$root/engine/GmlEdge.Core"
actual="$(cd "$dir" && find . -type f -not -path './bin/*' -not -path './obj/*' -print0 \
  | LC_ALL=C sort -z | xargs -0 sha256sum | sha256sum | cut -d' ' -f1)"
if [[ "${1:-}" != "--check" ]]; then
  echo "$actual"
  exit 0
fi
expected="$(grep -oE 'SHA-256 du dossier[^`]*`[0-9a-f]{64}`' "$root/engine/VERSION.md" | grep -oE '[0-9a-f]{64}' || true)"
if [[ -z "$expected" ]]; then
  echo "ERROR: no SHA-256 checksum found in engine/VERSION.md" >&2
  exit 1
fi
if [[ "$actual" != "$expected" ]]; then
  echo "ERROR: engine/GmlEdge.Core was modified (expected $expected, got $actual)." >&2
  echo "The engine must never be changed in this repository (constitution, principle III)." >&2
  exit 1
fi
echo "OK: engine/GmlEdge.Core matches engine/VERSION.md ($actual)"
