#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
root="${TQ_BUILD_DIR:-$PWD/Builds}"
apk="$root/Android/Turfquake.apk"
release="$root/Release/Turfquake-Android-arm64.apk"
: "${TQ_KEYSTORE:?Provide the path to your own signing keystore outside the checkout}"
: "${TQ_STORE_PASS_FILE:?Provide a private password file outside the checkout}"
tool="${APKSIGNER:-apksigner}"
mkdir -p "$root/Release"
set --
if [[ -n "${TQ_KEY_PASS_FILE:-}" && "$TQ_KEY_PASS_FILE" != "$TQ_STORE_PASS_FILE" ]]; then
    set -- --key-pass "file:$TQ_KEY_PASS_FILE"
fi
"$tool" sign --ks "$TQ_KEYSTORE" --ks-key-alias "${TQ_KEY_ALIAS:-turfquake}" \
    --ks-pass "file:$TQ_STORE_PASS_FILE" "$@" \
    --v4-signing-enabled false --out "$release" "$apk"
"$tool" verify --verbose --print-certs "$release"
