#!/usr/bin/env bash
# Archive already built players, including permission bits on Unix.
set -euo pipefail
cd "$(dirname "$0")/.."
src="$PWD"
root="${TQ_BUILD_DIR:-$PWD/Builds}"
out="$root/Release"
mkdir -p "$out"
export COPYFILE_DISABLE=1
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
archive() {
    local name=$1
    shift
    # Move the new archive into place only once the complete ZIP verifies.
    (cd "$work" && zip -y -q -r "$name" "$@" -x '*/.DS_Store' '*/._*' '*/__MACOSX/*')
    unzip -tq "$work/$name"
    mv -f "$work/$name" "$out/$name"
}
notices(){
    cp "$src/LICENSE" "$src/docs/Play.md" "$src/THIRD_PARTY.md" "$1/"
    mkdir -p "$1/Art/Fonts"
    cp "$src"/Art/Fonts/*-OFL.txt "$1/Art/Fonts/"
}
case "${1:-}" in
    Windows|Linux)
        mkdir -p "$work/Turfquake"
        rsync -a --exclude='*DoNotShip*' --exclude='*BackUpThisFolder*' --exclude='.DS_Store' \
            "$root/$1/" "$work/Turfquake/"
        notices "$work/Turfquake"
        if [[ "$1" == Windows ]];then
            test -s "$work/Turfquake/Turfquake.exe"
            archive Turfquake-Windows-x64.zip Turfquake
        else
            test -x "$work/Turfquake/Turfquake.x86_64"
            tar -C "$work" -czf "$work/Turfquake-Linux-x64.tar.gz" Turfquake
            gzip -t "$work/Turfquake-Linux-x64.tar.gz"
            mv -f "$work/Turfquake-Linux-x64.tar.gz" "$out/"
        fi;;
    macOS|Simulator)
        if [[ "$1" == macOS ]];then
            app="$root/macOS/Turfquake.app"
            name="Turfquake-macOS-Universal.zip"
            codesign --verify --strict --deep "$app"
        else
            app="$root/Xcode-Simulator/Build/Products/Release-iphonesimulator/Turfquake.app"
            name="Turfquake-iOS-Simulator-arm64.zip"
        fi
        test -e "$app/Info.plist" || test -e "$app/Contents/Info.plist"
        cp -R "$app" "$work/Turfquake.app"
        # Drop Xcode's absolute build paths in the debug symbol table.
        if [[ "$1" == Simulator ]];then xcrun strip -S "$work/Turfquake.app/Turfquake";fi
        notices "$work"
        archive "$name" Turfquake.app Art LICENSE Play.md THIRD_PARTY.md;;
    iOS)
        app="$root/Xcode-iOS/Build/Products/Release-iphoneos/Turfquake.app"
        test -s "$app/Turfquake"
        test ! -f "$app/embedded.mobileprovision"
        mkdir -p "$work/Payload"
        cp -R "$app" "$work/Payload/Turfquake.app"
        xcrun strip -S "$work/Payload/Turfquake.app/Turfquake"
        archive Turfquake-iOS-unsigned.ipa Payload;;
    Android) bash Tools/sign-android.sh;;
    checksums)
        cd "$out"
        shasum -a 256 Turfquake-Windows-x64.zip Turfquake-macOS-Universal.zip \
            Turfquake-Linux-x64.tar.gz Turfquake-Android-arm64.apk Turfquake-iOS-Simulator-arm64.zip \
            Turfquake-iOS-unsigned.ipa >"$work/SHA256SUMS"
        mv "$work/SHA256SUMS" .
        shasum -a 256 --check SHA256SUMS;;
    *) echo 'Choose Windows, macOS, Linux, Android, Simulator, iOS or checksums';exit 2;;
esac
