#!/bin/bash
# SPDX-License-Identifier: GPL-3.0-only
set -e
cd "$(dirname "$0")/.."
b=Assets/Plugins/SakuraInput.bundle
mkdir -p "$b/Contents/MacOS"
cat > "$b/Contents/Info.plist" <<'P'
<?xml version="1.0" encoding="UTF-8"?>
<plist version="1.0"><dict>
<key>CFBundleIdentifier</key><string>studio.sakuradi.input</string>
<key>CFBundleExecutable</key><string>SakuraInput</string>
<key>CFBundlePackageType</key><string>BNDL</string>
<key>CFBundleVersion</key><string>1</string>
</dict></plist>
P
clang -fobjc-arc -O3 -fblocks -arch arm64 -arch x86_64 -mmacosx-version-min=12.0 -framework Foundation -framework AVFoundation -framework AudioToolbox -framework CoreAudio -framework CoreText -framework CoreGraphics -bundle Tools/Input.m -o "$b/Contents/MacOS/SakuraInput"
codesign -fs - "$b"
