#!/bin/bash
# Usage: build.sh ios|ios-release|android|android-release — development builds use Google test ads, release builds live ads.
# iOS: Xcode project in Builds/iOS. Android: Builds/Android/smashit-dev.apk (emulator) or a signed .aab for Google Play
# (needs SMASH_KEYSTORE_PATH, SMASH_KEYSTORE_PASS, SMASH_KEY_ALIAS, SMASH_KEY_PASS; commit ProjectSettings afterwards:
# the version code moved on).
# Editor open: builds through the bridge. Editor closed: headless `unity run -executeMethod`.
cd "$(dirname "$0")/../.."
case "$1" in
  ios) method=Game.Editor.BuildScripts.BuildIos; target=iOS; output=Builds/iOS ;;
  ios-release) method=Game.Editor.BuildScripts.BuildIosRelease; target=iOS; output=Builds/iOS ;;
  android) method=Game.Editor.BuildScripts.BuildAndroid; target=Android; output=Builds/Android ;;
  android-release) method=Game.Editor.BuildScripts.BuildAndroidRelease; target=Android; output=Builds/Android ;;
  *) echo "usage: $0 ios|ios-release|android|android-release" >&2; exit 2 ;;
esac
if unity command editor_status --caller plugin --skill unity-cli 2>/dev/null | grep -q '"status":"ready"'; then
  script=$(mktemp -t build).cs
  printf '%s();\nreturn "built";\n' "$method" > "$script"
  unity command eval_file --file "$script" --timeout 1800 --caller plugin --skill unity-cli | tail -1 | cut -c1-400
  rm -f "$script"
else
  unity run "$PWD" --no-tail -l "Logs/build-$1.log" -- -buildTarget "$target" -executeMethod "$method" || {
    grep -E "error|\[BuildScripts\]" Logs/build-$1.log | tail -20; exit 1; }
  grep "\[BuildScripts\]" Logs/build-$1.log | tail -1
  # `unity run` can exit 0 after a failed build: trust BuildScripts' own report.
  grep -q "\[BuildScripts\] .* Succeeded" Logs/build-$1.log || {
    grep -E "UnityException|error CS|\[AdMobSetup\]|\[AndroidSigning\]|\[ReleaseSettings\]" Logs/build-$1.log | head -10; exit 1; }
fi
[ -d "$output" ] && echo "output: $output ($(du -sh "$output" | cut -f1))"
