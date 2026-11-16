#!/bin/bash
# Usage: test-filter.sh EditMode|PlayMode "<test filter>"
# Runs one fixture (or a "|"-joined set) headless with the Editor CLOSED, like batch-tests.sh but with -testFilter.
# Prints "total= passed= failed=" + failures; exit 1 on any failure.
cd "$(dirname "$0")/../.."
case "$1" in
  EditMode|PlayMode) platform=$1 ;;
  *) echo "usage: $0 EditMode|PlayMode \"<filter>\"" >&2; exit 2 ;;
esac
[ -n "$2" ] || { echo "usage: $0 EditMode|PlayMode \"<filter>\"" >&2; exit 2; }
version=$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt)
editor="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"
results="Logs/filter-results.xml"
rm -f "$results"
"$editor" -batchmode -projectPath "$PWD" -logFile "Logs/filter-batch.log" -runTests -testPlatform "$platform" \
  -testFilter "$2" -testResults "$PWD/$results" >/dev/null 2>&1
python3 - "$results" <<'PY'
import sys, xml.etree.ElementTree as ET
try: root = ET.parse(sys.argv[1]).getroot()
except (OSError, ET.ParseError) as e: print('no results:', e, '(see Logs/filter-batch.log)'); sys.exit(1)
print(f"total={root.get('total')} passed={root.get('passed')} failed={root.get('failed')}")
for case in root.iter('test-case'):
    if case.get('result') == 'Failed':
        msg = case.find('failure/message')
        print('FAIL', case.get('fullname'), ((msg.text if msg is not None else '') or '')[:300])
sys.exit(0 if int(root.get('total', 0)) > 0 and root.get('failed') == '0' else 1)
PY
