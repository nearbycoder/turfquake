#!/usr/bin/env bash
# Capture from the game with a graphics device. Do not use -nographics.
set -euo pipefail
cd "$(dirname "$0")/.."
version=$(awk '/^m_EditorVersion: /{ print $2 }' ProjectSettings/ProjectVersion.txt)
default_editor="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"
if [[ $(uname -s) == Linux ]];then default_editor="$HOME/Unity/Hub/Editor/$version/Editor/Unity";fi
editor="${UNITY_EDITOR:-$default_editor}"
root="${TQ_BUILD_DIR:-$PWD/Builds}"
export TQ_PHOTOS="${TQ_PHOTOS:-$root/Photos}"
export TQ_REEL="${TQ_REEL:-$root/Reel}"
mkdir -p "$root/Logs"
render() {
    local log="$root/Logs/$1.log"
    echo "Rendering $1. Log at $log"
    if ! "$editor" -batchmode -quit -projectPath "$PWD" -executeMethod "Turfquake.Editor.$1" -logFile "$log"; then
        tail -40 "$log"
        exit 1
    fi
}
case "${1:-all}" in
    all|stills|trailer) ;;
    *) echo 'Choose all, stills or trailer';exit 2 ;;
esac
if [[ "${1:-all}" != trailer ]];then
    render Portraits.Render
    render Photo.Screens
    npm run media
fi
if [[ "${1:-all}" != stills ]];then
    render Reel.Render
    npm run reel
fi
