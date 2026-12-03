#!/usr/bin/env bash
# db-restore.sh - restore a pg_dump (custom format) into one target.
# DESTRUCTIVE: drops and recreates every object in the target database.
# Takes an automatic safety backup of the target before touching anything.
#
# Usage:
#   db-restore.sh <dev|compose|staging> <dump-file>            # interactive confirm
#   db-restore.sh <dev|compose|staging> <dump-file> --yes      # skip the prompt - only after a human
#     explicitly named BOTH the target and the exact dump file in conversation.
set -euo pipefail
DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=_common.sh
source "$DIR/_common.sh"

YES=false
ARGS=()
for arg in "$@"; do
  case "$arg" in
    --yes) YES=true ;;
    *) ARGS+=("$arg") ;;
  esac
done
set -- "${ARGS[@]+"${ARGS[@]}"}"

TARGET="${1:?Usage: db-restore.sh <dev|compose|staging> <dump-file> [--yes]}"
DUMP_FILE="${2:?Usage: db-restore.sh <dev|compose|staging> <dump-file> [--yes]}"

[ -f "$DUMP_FILE" ] || { echo "Dump file not found: $DUMP_FILE" >&2; exit 1; }

resolve_target "$TARGET"

echo "About to restore into: $TARGET / database '$DB_NAME'"
echo "From dump file:        $DUMP_FILE"
echo "This DROPS AND RECREATES every object currently in that database."

if [ "$YES" != true ]; then
  read -r -p "Type the database name ($DB_NAME) to confirm: " CONFIRM
  if [ "$CONFIRM" != "$DB_NAME" ]; then
    echo "Confirmation text did not match - aborted, nothing was touched." >&2
    exit 1
  fi
fi

echo "Taking a pre-restore safety backup of $TARGET first..."
"$DIR/db-backup.sh" "$TARGET"

dbexec pg_restore -U "$DB_USER" -d "$DB_NAME" --clean --if-exists --no-owner < "$DUMP_FILE"

echo "Restore complete: $DUMP_FILE -> $TARGET/$DB_NAME."
echo "If the dump is older than the code, apply pending EF migrations (dotnet ef database update with both flags, or the migrator service)."
