#!/usr/bin/env bash
# db-backup.sh - pg_dump one target (custom format, compressed) to a backup folder OUTSIDE the repository,
# then prune to the most recent N dumps for that target.
#
# Usage: db-backup.sh <dev|compose|staging> [--keep N]     (default N=14)
# Backup folder: $BACKUP_DIR, else ~/db-backups/mono-reactnet/<target>.
# The dump holds real user data: never commit it, never print it.
set -euo pipefail
DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=_common.sh
source "$DIR/_common.sh"

TARGET="${1:?Usage: db-backup.sh <dev|compose|staging> [--keep N]}"
shift || true
KEEP=14
while [ $# -gt 0 ]; do
  case "$1" in
    --keep) KEEP="${2:?--keep requires a number}"; shift 2 ;;
    *) echo "Unknown argument: $1" >&2; exit 1 ;;
  esac
done

resolve_target "$TARGET"

OUT_DIR="$(backup_dir_for "$TARGET")"
mkdir -p "$OUT_DIR"
TIMESTAMP=$(date -u +%Y%m%dT%H%M%SZ)
OUT_FILE="${OUT_DIR}/${TARGET}-${DB_NAME}-${TIMESTAMP}.dump"

dbexec pg_dump -U "$DB_USER" -d "$DB_NAME" --format=custom --compress=9 > "$OUT_FILE"

SIZE=$(du -h "$OUT_FILE" 2>/dev/null | cut -f1 || echo "?")
echo "Backup written: $OUT_FILE ($SIZE)"
if [ "$TARGET" = staging ]; then
  echo "Remember: a dump that only exists on the server is not a real backup - copy it off the server."
fi

# Retention: keep only the most recent $KEEP dumps for this target.
mapfile -t OLD < <(ls -1t "${OUT_DIR}/${TARGET}-"*.dump 2>/dev/null | tail -n +"$((KEEP + 1))")
if [ "${#OLD[@]}" -gt 0 ]; then
  rm -f -- "${OLD[@]}"
  echo "Pruned ${#OLD[@]} older ${TARGET} backup(s), keeping the most recent ${KEEP}."
fi
