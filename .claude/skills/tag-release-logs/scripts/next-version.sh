#!/usr/bin/env bash
# next-version.sh — compute the next SemVer tag from Conventional Commits
# since the last reachable tag. Read-only: never creates or pushes anything.
#
# Usage:
#   next-version.sh                 # compute from the latest reachable tag
#   next-version.sh --base <tag>    # compute from a specific tag instead
#
# Output (stdout):
#   LAST_TAG=<tag-or-(none)>
#   NEXT_VERSION=vX.Y.Z            (empty if nothing releasable / no base tag)
#   BUMP=major|minor|patch         (empty if NEXT_VERSION is empty)
#
# Exit codes:
#   0 — a version was computed
#   1 — usage/environment error (not a git repo, unknown --base tag, bad args)
#   2 — no releasable commits since the base (only chore/docs/refactor/test/etc.)
#   3 — no tags exist yet — an initial version must be chosen manually
set -euo pipefail

BASE=""
while [ $# -gt 0 ]; do
  case "$1" in
    --base) BASE="${2:?--base requires a tag argument}"; shift 2 ;;
    -h|--help) sed -n '2,17p' "$0"; exit 0 ;;
    *) echo "Unknown argument: $1" >&2; exit 1 ;;
  esac
done

git rev-parse --is-inside-work-tree >/dev/null 2>&1 || { echo "Not a git repository." >&2; exit 1; }

if [ -z "$BASE" ]; then
  # Only vX.Y.Z tags are releases. Other tags (e.g. "backup/stage-pre-overwrite" safety
  # snapshots) are ignored so they're never mistaken for a SemVer base.
  BASE=$(git tag -l 'v[0-9]*' --sort=-v:refname | head -1)
fi

if [ -z "$BASE" ]; then
  echo "LAST_TAG=(none)"
  echo "NEXT_VERSION="
  echo "BUMP="
  echo "No existing vX.Y.Z tags found — pick an initial version manually (commonly v0.1.0 for a" >&2
  echo "pre-release-stage project, or v1.0.0 once it is genuinely production-ready), then" >&2
  echo "tag it directly rather than relying on this script for the very first release." >&2
  exit 3
fi

git rev-parse -q --verify "refs/tags/${BASE}" >/dev/null || {
  echo "Base tag not found: $BASE" >&2
  exit 1
}

# \x1f (US) separates subject/body within one record, \x1e (RS) separates records —
# both control characters are vanishingly unlikely to appear in real commit text,
# unlike a plain blank line or "|||", which commit bodies do sometimes contain.
# Must be "tformat:", not "format:" — "format:" silently inserts an extra newline
# between commits, which corrupts the custom %x1e-delimited record boundaries.
RECORDS=$(git log "${BASE}..HEAD" --no-merges --pretty=tformat:'%s%x1f%b%x1e' || true)

MAJOR=0 MINOR=0 PATCH=0
FEAT_COUNT=0 FIX_COUNT=0 OTHER_COUNT=0 BREAKING_COUNT=0

if [ -n "$RECORDS" ]; then
  while IFS=$'\x1f' read -r -d $'\x1e' SUBJECT BODY; do
    # git's pretty-format terminator/separator newline lands as a leading "\n"
    # on every record after the first — strip it before matching.
    SUBJECT="${SUBJECT#$'\n'}"
    [ -z "$SUBJECT" ] && continue

    IS_BREAKING=false
    case "$SUBJECT" in
      *'!:'*) IS_BREAKING=true ;;
    esac
    case "$BODY" in
      *'BREAKING CHANGE:'*) IS_BREAKING=true ;;
    esac
    if $IS_BREAKING; then
      BREAKING_COUNT=$((BREAKING_COUNT + 1))
      MAJOR=1
    fi

    case "$SUBJECT" in
      feat*) FEAT_COUNT=$((FEAT_COUNT + 1)); [ "$MAJOR" -eq 0 ] && MINOR=1 ;;
      fix*|perf*) FIX_COUNT=$((FIX_COUNT + 1)); [ "$MAJOR" -eq 0 ] && [ "$MINOR" -eq 0 ] && PATCH=1 ;;
      *) OTHER_COUNT=$((OTHER_COUNT + 1)) ;;
    esac
  done <<< "$RECORDS"
fi

if [ "$MAJOR" -eq 0 ] && [ "$MINOR" -eq 0 ] && [ "$PATCH" -eq 0 ]; then
  echo "LAST_TAG=$BASE"
  echo "NEXT_VERSION="
  echo "BUMP="
  echo "No feat/fix/perf/breaking commits since $BASE — nothing release-worthy." >&2
  echo "($OTHER_COUNT chore/docs/refactor/other commit(s) found.)" >&2
  exit 2
fi

# Strip a leading "v" and split on "." to get the numbers to bump from.
VERSION_CORE="${BASE#v}"
IFS='.' read -r BASE_MAJOR BASE_MINOR BASE_PATCH <<< "$VERSION_CORE"
BASE_MAJOR=${BASE_MAJOR:-0}; BASE_MINOR=${BASE_MINOR:-0}; BASE_PATCH=${BASE_PATCH:-0}

if [ "$MAJOR" -eq 1 ]; then
  NEXT="v$((BASE_MAJOR + 1)).0.0"
  BUMP=major
elif [ "$MINOR" -eq 1 ]; then
  NEXT="v${BASE_MAJOR}.$((BASE_MINOR + 1)).0"
  BUMP=minor
else
  NEXT="v${BASE_MAJOR}.${BASE_MINOR}.$((BASE_PATCH + 1))"
  BUMP=patch
fi

echo "LAST_TAG=$BASE"
echo "NEXT_VERSION=$NEXT"
echo "BUMP=$BUMP"
echo "Breakdown: $FEAT_COUNT feat, $FIX_COUNT fix/perf, $BREAKING_COUNT breaking, $OTHER_COUNT other" >&2
