#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
cd "${TQ_BUILD_DIR:-$PWD/Builds}"
target="${1:-Simulator}"
case "$target" in
  Simulator) sdk=iphonesimulator; dst="generic/platform=iOS Simulator" ;;
  iOS) sdk=iphoneos; dst="generic/platform=iOS" ;;
  *) echo 'Choose iOS or Simulator'; exit 2 ;;
esac
mkdir -p Logs
xcodebuild -project "$target/Unity-iPhone.xcodeproj" -scheme Unity-iPhone \
  -configuration Release -sdk "$sdk" -destination "$dst" \
  -derivedDataPath "$PWD/Xcode-$target" CODE_SIGNING_ALLOWED=NO \
  CODE_SIGNING_REQUIRED=NO ENABLE_USER_SCRIPT_SANDBOXING=NO \
  build >"Logs/$target-Xcode.log" 2>&1 || {
    grep -E 'error:|failed:|BUILD FAILED' "Logs/$target-Xcode.log" |tail -25
    exit 1
  }
tail -5 "Logs/$target-Xcode.log"
