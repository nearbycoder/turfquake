#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
version=$(awk '/^m_EditorVersion: /{ print $2 }' ProjectSettings/ProjectVersion.txt)
default_editor="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"
if [[ $(uname -s) == Linux ]];then default_editor="$HOME/Unity/Hub/Editor/$version/Editor/Unity";fi
editor="${UNITY_EDITOR:-$default_editor}"
export TQ_BUILD_DIR="${TQ_BUILD_DIR:-$PWD/Builds}"
mkdir -p "$TQ_BUILD_DIR/Logs"
target="${1:-macOS}"
case "$target" in
  TestControllers)
    log="$TQ_BUILD_DIR/Logs/Controllers.log"
    if ! "$editor" -batchmode -quit -projectPath "$PWD" -executeMethod Turfquake.Editor.ControllerChecks.Run -logFile "$log"; then
      grep -iE 'error CS|exception:|failed at|failed to resolve' "$log" | tail -20
      exit 1
    fi
    grep 'TURFQUAKE XINPUT PASSED' "$log"
    exit 0 ;;
  macOS) platform=StandaloneOSX ;;
  Windows) platform=StandaloneWindows64 ;;
  Linux) platform=StandaloneLinux64 ;;
  Android) platform=Android ;;
  iOS) platform=iOS; export TQ_IOS_SIMULATOR=0 ;;
  Simulator) platform=iOS; export TQ_IOS_SIMULATOR=1 ;;
  Web) platform=WebGL ;;
  *) echo "Expected Web, macOS, Linux, Windows, Android, Simulator, iOS or TestControllers"; exit 2 ;;
esac
log="$TQ_BUILD_DIR/Logs/$target.log"
echo "Building $target. Log at $log"
if ! "$editor" -batchmode -quit -projectPath "$PWD" -buildTarget "$platform" -executeMethod Turfquake.Editor.Ship.Run -logFile "$log"; then
  grep -iE 'error CS|error:|BuildFailedException|exception:|compiler error|shader error|failed to resolve' "$log" |tail -40
  exit 1
fi
grep -E 'Turfquake [a-zA-Z0-9]+: Succeeded' "$log"
