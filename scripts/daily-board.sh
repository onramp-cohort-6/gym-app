#!/usr/bin/env bash
# Daily board updater for the GymHive project board (org onramp-cohort-6, project 2).
#
#   scripts/daily-board.sh             move cards and post the report
#   scripts/daily-board.sh --dry-run   read only: print what would move and the report
#
# What it does (only on a sprint working day; Dec 25, Jan 1 and dates outside the calendar do nothing):
#   1. Moves every card with Sprint = current sprint, Start date <= today and Status = Backlog to Ready.
#      It never moves a card backwards and never touches In progress, In review or Done.
#   2. Builds the report: per Owner Done / In progress / Ready / Late for the current sprint, the late cards
#      by title (Late = Start date < today and Status not Done, any sprint), and the sprint total done/all.
#   3. Posts the report as a comment on the open issue "Daily board status" (created and pinned if missing)
#      and appends it to the job summary.
#
# Needs gh, jq, python3. Reads the token from the environment (GH_TOKEN) and never prints it.
# DAILY_BOARD_TODAY=YYYY-MM-DD overrides today's date (testing only).
set -euo pipefail

ORG="onramp-cohort-6"
REPO="$ORG/gym-app"
PROJECT=2
TITLE="Daily board status"
DRY=0
[ "${1:-}" = "--dry-run" ] && DRY=1

TODAY="${DAILY_BOARD_TODAY:-$(TZ=Asia/Beirut date +%F)}"
TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

# ---- sprint calendar ---------------------------------------------------------------------------
case "$TODAY" in
  2026-12-25 | 2027-01-01) echo "$TODAY is a day off: nothing to do."; exit 0 ;;
  2026-12-1[4-6]) SPRINT=S0 ;;
  2026-12-1[7-9] | 2026-12-20) SPRINT=S1 ;;
  2026-12-2[1-4]) SPRINT=S2 ;;
  2026-12-2[6-9] | 2026-12-30) SPRINT=S3 ;;
  2026-12-31 | 2027-01-0[2-5]) SPRINT=S4 ;;
  *) echo "$TODAY is outside the sprint calendar (2026-12-14 to 2027-01-05): nothing to do."; exit 0 ;;
esac
echo "Today $TODAY, sprint $SPRINT$([ "$DRY" = 1 ] && echo ' (dry run: nothing will change)')"

# ---- board ids ---------------------------------------------------------------------------------
PID=$(gh project view "$PROJECT" --owner "$ORG" --format json --jq .id)
gh project field-list "$PROJECT" --owner "$ORG" --format json >"$TMP/fields.json"
STATUS_FIELD=$(jq -r '.fields[]|select(.name=="Status")|.id' "$TMP/fields.json")
READY_OPTION=$(jq -r '.fields[]|select(.name=="Status")|.options[]|select(.name=="Ready")|.id' "$TMP/fields.json")
[ -n "$STATUS_FIELD" ] && [ -n "$READY_OPTION" ] || { echo "Status/Ready not found on the board" >&2; exit 1; }

# ---- read every card (Start date is an organization Issue field, read from the issue) ----------
# shellcheck disable=SC2016
gh api graphql --paginate -F pid="$PID" -f query='
query($pid:ID!,$endCursor:String){
  node(id:$pid){... on ProjectV2{items(first:100,after:$endCursor){
    pageInfo{hasNextPage endCursor}
    nodes{
      id
      sprint:fieldValueByName(name:"Sprint"){... on ProjectV2ItemFieldSingleSelectValue{name}}
      status:fieldValueByName(name:"Status"){... on ProjectV2ItemFieldSingleSelectValue{name}}
      owner:fieldValueByName(name:"Owner"){... on ProjectV2ItemFieldSingleSelectValue{name}}
      content{... on Issue{number title issueFieldValues(first:10){nodes{
        ... on IssueFieldDateValue{field{... on IssueFieldDate{name}} value}}}}}
    }}}}}' \
  --jq '.data.node.items.nodes[]
        | select(.content.number != null and .sprint != null)
        | {item:.id, number:.content.number, title:.content.title, sprint:.sprint.name,
           status:(.status.name // "none"), owner:(.owner.name // "Unassigned"),
           start:([.content.issueFieldValues.nodes[]|select(.field.name=="Start date")|.value]|first // null)}' \
  >"$TMP/cards.jsonl"
echo "Read $(wc -l <"$TMP/cards.jsonl") cards with a Sprint"

# ---- decide the moves and build the report -----------------------------------------------------
python3 -I - "$TMP/cards.jsonl" "$TODAY" "$SPRINT" "$TMP/moves.tsv" >"$TMP/report.md" <<'PY'
import json, sys
from collections import OrderedDict

path, today, sprint, moves_path = sys.argv[1:5]
cards = [json.loads(l) for l in open(path) if l.strip()]

moves = [c for c in cards
         if c["sprint"] == sprint and c["status"] == "Backlog" and c["start"] and c["start"] <= today]
moved = {c["item"] for c in moves}
with open(moves_path, "w") as f:
    for c in moves:
        f.write(f'{c["item"]}\t{c["number"]}\t{c["title"]}\n')

def status(c):  # the status after today's moves
    return "Ready" if c["item"] in moved else c["status"]

def late(c):
    return bool(c["start"]) and c["start"] < today and status(c) != "Done"

cur = [c for c in cards if c["sprint"] == sprint]
owners = OrderedDict((o, None) for o in ("Yasser", "Layla", "Ali"))
for c in cards:
    owners.setdefault(c["owner"], None)

print(f"### Daily board status: {today} ({sprint})\n")
print(f"Moved to Ready today: **{len(moves)}**")
for c in moves:
    print(f'- #{c["number"]} {c["title"]}')
print("\n| Owner | Done | In progress | Ready | Late |\n|---|---|---|---|---|")
tot = [0, 0, 0, 0]
for o in owners:
    mine = [c for c in cur if c["owner"] == o]
    row = [sum(status(c) == "Done" for c in mine),
           sum(status(c) in ("In progress", "In review") for c in mine),
           sum(status(c) == "Ready" for c in mine),
           sum(late(c) for c in cards if c["owner"] == o)]
    if not mine and not row[3]:
        continue
    tot = [a + b for a, b in zip(tot, row)]
    print(f"| {o} | {row[0]} | {row[1]} | {row[2]} | {row[3]} |")
print(f"| **All** | {tot[0]} | {tot[1]} | {tot[2]} | {tot[3]} |")
done = sum(status(c) == "Done" for c in cur)
print(f"\nSprint {sprint}: **{done} / {len(cur)}** done. In progress includes In review. "
      "Late counts every sprint.\n")
late_cards = sorted((c for c in cards if late(c)), key=lambda c: (c["owner"], c["start"], c["number"]))
if late_cards:
    print("**Late cards**")
    for o in owners:
        mine = [c for c in late_cards if c["owner"] == o]
        if mine:
            print(f"\n{o}")
            for c in mine:
                print(f'- #{c["number"]} {c["title"]} (start {c["start"]}, {status(c)})')
else:
    print("No late cards.")
PY

# ---- apply the moves ---------------------------------------------------------------------------
moved=0
while IFS=$'\t' read -r item number title; do
  [ -n "$item" ] || continue
  if [ "$DRY" = 1 ]; then
    echo "would move #$number to Ready: $title"
  else
    gh project item-edit --id "$item" --project-id "$PID" --field-id "$STATUS_FIELD" \
      --single-select-option-id "$READY_OPTION" >/dev/null
    echo "moved #$number to Ready: $title"
  fi
  moved=$((moved + 1))
done <"$TMP/moves.tsv"
echo "cards to move: $moved"

echo
cat "$TMP/report.md"
[ -z "${GITHUB_STEP_SUMMARY:-}" ] || cat "$TMP/report.md" >>"$GITHUB_STEP_SUMMARY"

# ---- post the report on the pinned issue -------------------------------------------------------
if [ "$DRY" = 1 ]; then
  echo; echo "(dry run: no comment posted, no issue created)"
  exit 0
fi
ISSUE=$(gh issue list --repo "$REPO" --state open --search "\"$TITLE\" in:title" --json number,title \
  --jq "[.[]|select(.title==\"$TITLE\")][0].number // empty")
if [ -z "$ISSUE" ]; then
  printf 'One comment per working day with the board status. Posted by `scripts/daily-board.sh`.\n' >"$TMP/intro.md"
  url=$(gh issue create --repo "$REPO" --title "$TITLE" --body-file "$TMP/intro.md")
  ISSUE="${url##*/}"
  nid=$(gh issue view "$ISSUE" --repo "$REPO" --json id -q .id)
  gh api graphql -f query='mutation($i:ID!){pinIssue(input:{issueId:$i}){issue{number}}}' -f i="$nid" >/dev/null \
    || echo "warning: could not pin issue #$ISSUE (pin it by hand)" >&2
fi
gh issue comment "$ISSUE" --repo "$REPO" --body-file "$TMP/report.md" >/dev/null
echo "Report posted on #$ISSUE"
