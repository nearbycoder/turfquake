#!/usr/bin/env bash
# Use a dedicated, booted iPhone Simulator. Requires Xcode and XcodeGen.
set -euo pipefail
cd "$(dirname "$0")/.."
id="${1:?Pass the UDID of a running iPhone simulator}"
root="${TQ_BUILD_DIR:-$PWD/Builds}"
app="${2:-$root/Xcode-Simulator/Build/Products/Release-iphonesimulator/Turfquake.app}"
xcrun simctl install "$id" "$app"
mkdir -p "$root/Tests"
testdir=$(mktemp -d "$root/Tests/iOS.XXXXXX")
cp -R Tests/iOS/. "$testdir/"
cd "$testdir"
xcodegen
xcodebuild test -scheme Verify -project TurfquakeVerification.xcodeproj \
    -destination "platform=iOS Simulator,id=$id" -derivedDataPath "$PWD/Derived" \
    -parallel-testing-enabled NO -resultBundlePath "$PWD/Report.xcresult" >test.log 2>&1 || {
    tail -40 test.log;exit 1
}
xcrun xcresulttool export attachments --path Report.xcresult --output-path Captures
echo "Review the nine screenshots in $PWD/Captures"
