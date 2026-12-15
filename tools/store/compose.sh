#!/usr/bin/env bash
# Adds the captions (captions.txt) to the raw frames from render-raw.sh: docs/store/screenshots/raw/X.png → docs/store/screenshots/X.png.
set -euo pipefail
cd "$(dirname "$0")/../.."
chrome="/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
[ -x "$chrome" ] || { echo "needs Google Chrome" >&2; exit 1; }
enc() { python3 -c 'import sys,urllib.parse;print(urllib.parse.quote(sys.argv[1]))' "$1"; }
root="$PWD"
grep -v '^#' tools/store/captions.txt | while IFS='|' read -r name a b bg tilt; do
  [ -z "$name" ] && continue
  raw="docs/store/screenshots/raw/$name.png"
  [ -f "$raw" ] || { echo "missing $raw (run render-raw.sh)" >&2; exit 1; }
  url="file://$root/tools/store/frame.html?img=$(enc "../../$raw")&a=$(enc "$a")&b=$(enc "$b")&bg=$(enc "$bg")&tilt=$tilt"
  "$chrome" --headless=new --disable-gpu --hide-scrollbars --force-device-scale-factor=1 --allow-file-access-from-files \
    --window-size=1080,1920 --virtual-time-budget=3000 --screenshot="$root/docs/store/screenshots/$name.png" "$url" >/dev/null 2>&1
  echo "composed $name"
done
