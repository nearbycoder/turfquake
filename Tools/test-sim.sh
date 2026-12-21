#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
if [[ -n "${UNITY_EDITOR:-}" ]]; then
  export PATH="${UNITY_EDITOR%/MacOS/Unity}/Resources/Scripting/MonoBleedingEdge/bin:$PATH"
elif [[ $(uname -s) == Darwin ]]; then
  export PATH="/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/Resources/Scripting/MonoBleedingEdge/bin:$PATH"
fi
out=$(mktemp -d)
trap 'rm -rf "$out"' EXIT
mcs -langversion:latest -optimize+ Assets/Scripts/Core/*.cs Tests/*.cs -out:"$out/MatchTests.exe"
mono "$out/MatchTests.exe" "$@"
