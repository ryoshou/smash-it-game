#!/usr/bin/env bash
# Renders the raw gameplay frames for the Play screenshots (editor closed) into docs/store/screenshots/raw/.
# Each line: name|level|extra snapshot.sh flags. Captions are added by compose.sh.
set -euo pipefail
cd "$(dirname "$0")/../.."
out=docs/store/screenshots/raw
mkdir -p "$out"
while IFS='|' read -r name level flags; do
  [ -z "$name" ] && continue
  echo "rendering $name"
  # shellcheck disable=SC2086
  tools/unity/snapshot.sh "$out/$name.png" "$level" --size 1080x1920 $flags
done < tools/store/shots.txt
