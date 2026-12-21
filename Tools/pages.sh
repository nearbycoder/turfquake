#!/usr/bin/env bash
# Publish just the tracked website and staged Unity player, leaving the
# working branch, index, untracked files, signing material and local builds alone.
set -euo pipefail
cd "$(dirname "$0")/.."
remote="${1:-origin}"
ref=refs/heads/gh-pages
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
gitdir=$(git rev-parse --absolute-git-dir)
source=$(git rev-parse --short HEAD)
if ! git diff --quiet HEAD -- Site;then
    echo "Commit the site edits before publishing.";exit 1
fi
parent=
if git ls-remote --exit-code --heads "$remote" "$ref" > /dev/null;then
    git fetch --quiet "$remote" "$ref"
    parent=$(git rev-parse FETCH_HEAD)
fi
mkdir "$work/export"
git archive HEAD:Site | tar -x -C "$work/export"
git show HEAD:LICENSE >"$work/export/LICENSE"
mkdir -p "$work/export/play/Build"
cp Site/play/offline.js "$work/export/play/"
for file in Web.loader.js Web.data.unityweb Web.framework.js.unityweb Web.wasm.unityweb;do
    test -s "Site/play/Build/$file" || { echo "Run npm run stage first.";exit 1; }
    cp "Site/play/Build/$file" "$work/export/play/Build/"
done
# Index outside the published tree, including for linked worktrees.
export GIT_DIR="$gitdir" GIT_WORK_TREE="$work/export" GIT_INDEX_FILE="$work/pages.index"
cd "$GIT_WORK_TREE"
git read-tree --empty
git add -f -- .
tree=$(git write-tree)
set --
if [[ -n "$parent" ]];then
    if [[ "$(git rev-parse "$parent^{tree}")" == "$tree" ]];then
        echo "Site is already published.";exit 0
    fi
    set -- -p "$parent"
fi
tip=$(git commit-tree "$tree" "$@" -m "Publish Turfquake from $source")
git push "$remote" "$tip:$ref"
