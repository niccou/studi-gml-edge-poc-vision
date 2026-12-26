#!/usr/bin/env bash
# Builds the GitHub Pages site of the viewer (FR-020) and checks that no personal data is in it.
#   scripts/pages-site.sh build <folder>   demo replays + files tracked by Git, then check
#   scripts/pages-site.sh check <folder>   guard only (also used by the CI to test the guard itself)
# The real trace is never published: only data/lyon/ and the fictive Sensor Logger export of the tests.
set -euo pipefail
cd "$(dirname "$0")/.."

REPLAYS=(replays/lyon.json replays/lille-fictif.json)

# Site files from Git only: an untracked file (viewer/replay.json, data-perso/...) can never be copied.
tracked_site_files() {
  git ls-files -- viewer assets/charte | grep -v '^viewer/tests/' | sed 's|^viewer/||'
}

check() {
  local site=$1 failed=0
  if [[ -n "$(git ls-files -- data-perso)" ]]; then
    echo "ERREUR : data-perso/ : fichier suivi par Git (principe IV)" >&2
    failed=1
  fi
  local expected actual
  expected=$( { tracked_site_files; printf '%s\n' "${REPLAYS[@]}"; } | sort)
  actual=$(cd "$site" && find . -type f | sed 's|^\./||' | sort)
  local unexpected
  unexpected=$(comm -13 <(echo "$expected") <(echo "$actual"))
  if [[ -n "$unexpected" ]]; then
    echo "ERREUR : $site : fichier hors de la liste attendue :" >&2
    echo "$unexpected" | sed 's/^/  /' >&2
    failed=1
  fi
  if [[ -d data-perso ]]; then
    local personal
    personal=$(find data-perso -type f -exec sha256sum {} + | cut -d' ' -f1 | sort -u)
    if [[ -n "$personal" ]]; then
      while read -r sum file; do
        if grep -qx "$sum" <<<"$personal"; then
          echo "ERREUR : $site/$file : identique à un fichier de data-perso/" >&2
          failed=1
        fi
      done < <(cd "$site" && find . -type f -exec sha256sum {} + | sed 's|  \./| |')
    fi
  fi
  if (( failed )); then
    exit 1
  fi
  echo "Site $site : $(echo "$actual" | wc -l) fichiers, aucune donnée de data-perso/"
}

build() {
  local site=$1
  rm -rf "$site"
  mkdir -p "$site/replays"
  while read -r file; do
    local source=viewer/$file
    [[ $file == assets/charte/* ]] && source=$file
    mkdir -p "$site/$(dirname "$file")"
    cp "$source" "$site/$file"
  done < <(tracked_site_files)
  dotnet run --project src/GmlEdge.Replay -- --zone data/lyon/lyon_polygon.json --gps data/lyon/truck_gps.json \
    --accelerometer data/lyon/accelerometer_data.csv --output "$site/replays/lyon.json" --no-open
  dotnet run --project src/GmlEdge.Replay -- --zone data/lille/zfe-lille.json \
    --gps tests/GmlEdge.Replay.Tests/data/lille-approche/gps.json \
    --accelerometer tests/GmlEdge.Replay.Tests/data/lille-approche/accel.csv \
    --output "$site/replays/lille-fictif.json" --no-open
  check "$site"
}

case "${1:-}" in
  build | check) [[ $# -eq 2 ]] || { echo "Usage : $0 build|check <dossier>" >&2; exit 2; }; "$1" "$2" ;;
  *) echo "Usage : $0 build|check <dossier>" >&2; exit 2 ;;
esac
