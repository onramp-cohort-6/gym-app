#!/usr/bin/env bash
# create-tag.sh — create an annotated SemVer tag and push it to origin.
# Defaults to a dry run; nothing is created or pushed unless --yes is passed.
#
# Usage:
#   create-tag.sh vX.Y.Z                       # preview only (default, safe)
#   create-tag.sh vX.Y.Z --yes                 # actually tag + push
#   create-tag.sh vX.Y.Z --yes --message "..." # custom annotation text (plain,
#                                               # no AI attribution — see SKILL.md)
#
# Exit codes:
#   0 — dry run printed, or tag created + pushed successfully
#   1 — usage/validation error (bad version format, tag already exists, not a repo)
set -euo pipefail

VERSION="${1:?Usage: create-tag.sh vX.Y.Z [--yes] [--message TEXT]}"
shift || true

YES=false
MESSAGE=""
while [ $# -gt 0 ]; do
  case "$1" in
    --yes) YES=true; shift ;;
    --message) MESSAGE="${2:?--message requires a value}"; shift 2 ;;
    -h|--help) sed -n '2,10p' "$0"; exit 0 ;;
    *) echo "Unknown argument: $1" >&2; exit 1 ;;
  esac
done

git rev-parse --is-inside-work-tree >/dev/null 2>&1 || { echo "Not a git repository." >&2; exit 1; }

if ! [[ "$VERSION" =~ ^v[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z.-]+)?$ ]]; then
  echo "Not a valid SemVer tag: '$VERSION' (expected vX.Y.Z, optionally -prerelease)" >&2
  exit 1
fi

if git rev-parse -q --verify "refs/tags/${VERSION}" >/dev/null; then
  echo "Tag $VERSION already exists locally — refusing to overwrite. Delete it first" >&2
  echo "if this was a mistake (git tag -d $VERSION), or pick a different version." >&2
  exit 1
fi

if git ls-remote --tags --exit-code origin "refs/tags/${VERSION}" >/dev/null 2>&1; then
  echo "Tag $VERSION already exists on origin — refusing to overwrite." >&2
  exit 1
fi

MESSAGE="${MESSAGE:-$VERSION}"

if [ "$YES" != true ]; then
  echo "[dry run] would create annotated tag: git tag -a \"$VERSION\" -m \"$MESSAGE\""
  echo "[dry run] would push it with:         git push origin \"$VERSION\""
  echo "Re-run with --yes to actually create and push."
  exit 0
fi

git tag -a "$VERSION" -m "$MESSAGE"
git push origin "$VERSION"
echo "Created and pushed tag: $VERSION"
