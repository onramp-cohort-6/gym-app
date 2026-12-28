#!/usr/bin/env bash
# Version numbers of the releases, from Git tags and Conventional Commits. Run in a clone with full history and tags.
#
#   release-version.sh rc        the tag for a stage commit: vX.Y.Z-rc.N
#   release-version.sh final     the tag for a main commit: the vX.Y.Z of the rc that has the same files
#   release-version.sh notes T   changelog of tag T: the commits since the previous final tag
#
# X.Y.Z is the last final tag bumped by the commits since it (breaking: major, feat: minor, anything else:
# patch); FIRST_VERSION while there is none. N is one above the highest rc of X.Y.Z. A commit that already
# has a tag of the asked kind keeps it, so running again changes nothing.
set -euo pipefail

FIRST_VERSION=${FIRST_VERSION:-0.2.0}
FINAL='^v[0-9]+\.[0-9]+\.[0-9]+$'
RC='^v[0-9]+\.[0-9]+\.[0-9]+-rc\.[0-9]+$'

die() { printf '%s\n' "$*" >&2; exit 1; }
# tags <pattern> [git tag arguments]: matching tags, lowest version first.
tags() {
  local pattern=$1
  shift
  git tag "$@" | { grep -E "$pattern" || true; } | sort -V
}

next_base() {
  local last major minor patch log
  last=$(tags "$FINAL" -l | tail -n 1)
  if [ -z "$last" ]; then
    echo "$FIRST_VERSION"
    return
  fi
  IFS=. read -r major minor patch <<<"${last#v}"
  log=$(git log --no-merges --format='%s%n%b' "$last..HEAD")
  if grep -qE '^[a-z]+(\([^)]*\))?!:|^BREAKING[ -]CHANGE:' <<<"$log"; then
    echo "$((major + 1)).0.0"
  elif grep -qE '^feat(\([^)]*\))?:' <<<"$log"; then
    echo "$major.$((minor + 1)).0"
  else
    echo "$major.$minor.$((patch + 1))"
  fi
}

rc() {
  local existing base highest
  existing=$(tags "$RC" --points-at HEAD | tail -n 1)
  if [ -n "$existing" ]; then
    echo "$existing"
    return
  fi
  base=$(next_base)
  highest=$(tags "^v${base//./\\.}-rc\.[0-9]+$" -l | tail -n 1)
  echo "v$base-rc.$((${highest:+${highest##*.}} + 1))"
}

final() {
  local existing tree tag match='' version
  existing=$(tags "$FINAL" --points-at HEAD | tail -n 1)
  if [ -n "$existing" ]; then
    echo "$existing"
    return
  fi
  tree=$(git rev-parse 'HEAD^{tree}')
  for tag in $(tags "$RC" -l); do
    if [ "$(git rev-parse "$tag^{tree}")" = "$tree" ]; then match=$tag; fi
  done
  [ -n "$match" ] || die "no rc tag has the files of this commit: did the stage run for it succeed?"
  version=${match%-rc.*}
  if git rev-parse -q --verify "refs/tags/$version" >/dev/null; then
    die "$version already exists on another commit"
  fi
  echo "$version"
}

notes() {
  local tag=$1 previous range title pattern lines
  previous=$({ tags "$FINAL" -l; echo "$tag"; } | sort -Vu | grep -xF -B1 "$tag" | head -n 1)
  range=HEAD
  if [ "$previous" != "$tag" ]; then range="$previous..HEAD"; fi
  for pattern in 'Features=^feat' 'Fixes=^(fix|perf)'; do
    title=${pattern%%=*}
    lines=$(git log --no-merges --format='%s' "$range" | { grep -E "${pattern#*=}(\([^)]*\))?!?:" || true; })
    [ -n "$lines" ] || continue
    printf '## %s\n\n' "$title"
    # A release body has a size limit, and the first release covers the whole history.
    sed -n '1,200s/^/- /p' <<<"$lines"
    if [ "$(wc -l <<<"$lines")" -gt 200 ]; then echo "- and more"; fi
    echo
  done
  if [ "$previous" != "$tag" ]; then echo "Changes since $previous."; else echo "First release."; fi
}

case "${1:-}" in
  rc) rc ;;
  final) final ;;
  notes) notes "${2:?tag}" ;;
  *) die "usage: release-version.sh rc | final | notes <tag>" ;;
esac
