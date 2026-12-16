#!/bin/bash
# SPDX-License-Identifier: GPL-3.0-only
set -euo pipefail
cd "$(dirname "$0")/.."
root="$PWD/Build"
mkdir -p "$root/qa"
app="$root/Sakura.app"
info="$app/Contents/Info.plist"
/usr/libexec/PlistBuddy -c 'Print NSMicrophoneUsageDescription' "$info" >/dev/null 2>&1 || /usr/libexec/PlistBuddy -c 'Add :NSMicrophoneUsageDescription string Analyse guitar notes locally for gameplay.' "$info"
codesign --force --deep --sign - "$app"
"$app/Contents/MacOS/Sakura Strings" -screen-width 540 -screen-height 960 -screen-fullscreen 0 -sakuraQA "$root/qa" -logFile "$root/qa.log"
log="$root/qa.log"
grep 'Audio lab PASS' "$log"
grep 'Calibration QA True 32' "$log"
grep 'Tap QA 1' "$log"
grep -E 'Bloom QA count=[1-9]' "$log"
grep -E 'Bough check clusters=[1-9].*strikes=[1-9]' "$log"
grep -E "^DEMO END 175 0 0 best=175" "$log"
grep -E "^AI QA 45 0 0 .*style [1-9]" "$log"
test "$(grep -c 'Unity check .*playing=True' "$log")" -eq 12
if grep -E 'Exception:|QA timeout|Lead unavailable' "$log"; then exit 1; fi
