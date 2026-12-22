#!/usr/bin/env bash
# Regenerates the Dart API client in lib/infrastructure/api/generated/ from openapi/v1.json.
#
#   tool/generate_api.sh                     regenerate from the committed snapshot
#   tool/generate_api.sh --from <url|file>   refresh the snapshot first, for example
#                                            --from http://localhost:5121/openapi/v1.json
#
# Run it from anywhere; it works in Core.Mobile/. Never edit the generated folder by hand: it is deleted and
# written again on every run.
set -euo pipefail

usage() { sed -n '2,9p' "$0" | sed 's/^# \{0,1\}//'; }

from=""
while [ $# -gt 0 ]; do
  case "$1" in
    --from)
      from="${2:-}"
      [ -n "$from" ] || { echo "--from needs a URL or a file." >&2; exit 2; }
      shift 2
      ;;
    -h | --help) usage; exit 0 ;;
    *) echo "Unknown argument: $1" >&2; usage >&2; exit 2 ;;
  esac
done

cd "$(dirname "$0")/.."
generated=lib/infrastructure/api/generated

if [ -n "$from" ]; then
  tmp=$(mktemp)
  trap 'rm -f "$tmp"' EXIT
  case "$from" in
    http://* | https://*) curl -fsS "$from" -o "$tmp" ;;
    *) cp "$from" "$tmp" ;;
  esac
  mv "$tmp" openapi/v1.json
  echo "Snapshot updated from $from"
fi

rm -rf "$generated"
fvm dart run swagger_parser
fvm dart run build_runner build --delete-conflicting-outputs
fvm dart format "$generated"
echo "Generated $generated from openapi/v1.json"
