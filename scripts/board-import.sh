#!/usr/bin/env bash
# Import the GymHive plan (docs/plan/board-items.json) as GitHub issues on the project board.
#
#   scripts/board-import.sh --dry-run [S0|S1|...|all] [N]   print what would be created (first N items)
#   scripts/board-import.sh S0                              create the issues of one sprint
#   scripts/board-import.sh all                             create every item
#   scripts/board-import.sh --links                         second pass: "Depends on" as issue links
#
# Idempotent: an item whose title "[ID] ..." already exists as an issue is skipped.
# Needs gh (scopes repo + project), jq, python3. Never prints or stores tokens.
set -euo pipefail

OWNER="onramp-cohort-6"
REPO="$OWNER/gym-app"
PROJECT=2
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PLAN="$ROOT/docs/plan/board-items.json"
TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

DRY=0
LINKS=0
SPRINT="all"
LIMIT=100000
while [ $# -gt 0 ]; do
  case "$1" in
    --dry-run) DRY=1 ;;
    --links) LINKS=1 ;;
    S[0-4]|all) SPRINT="$1" ;;
    [0-9]*) LIMIT="$1" ;;
    *) echo "unknown argument: $1" >&2; exit 2 ;;
  esac
  shift
done

# ---- issue numbers that exist: "[ID] title" -> number ------------------------------------------
gh issue list --repo "$REPO" --state all --limit 1000 --json number,title >"$TMP/issues.json"
# map: ID -> number
jq 'map(select(.title|test("^\\[[^\\]]+\\] ")) | {key:(.title|capture("^\\[(?<id>[^\\]]+)\\]").id), value:.number}) | from_entries' \
  "$TMP/issues.json" >"$TMP/idmap.json"

# ---- body text of one item (arg: id), with dependencies as links when known ---------------------
render_body() {
  python3 -I - "$PLAN" "$TMP/idmap.json" "$1" <<'PY'
import json, re, sys
plan = json.load(open(sys.argv[1]))
idmap = json.load(open(sys.argv[2]))
it = next(i for i in plan if i["id"] == sys.argv[3])
deps = [d for d in re.split(r",\s*", it["depends_on"]) if d]
dep_txt = ", ".join(f"#{idmap[d]} ({d})" if d in idmap else d for d in deps) or "none"
crit = [c.strip() for c in re.split(r";\s*", it["acceptance"]) if c.strip()]
print(f"""**Feature:** {it['feature'] or '(none)'}
**Owner:** {it['owner']} | **Sprint:** {it['sprint']} | **Day:** {it['day']} | **Size:** {it['size']} | **Layer:** {it['layer']}
**Refs:** {it['refs'] or '(none)'}

### Acceptance criteria
""" + "\n".join(f"- [ ] {c}" for c in crit) + f"""

Depends on: {dep_txt}""")
PY
}

# ---- second pass: rewrite "Depends on" with issue links -----------------------------------------
if [ "$LINKS" = 1 ]; then
  n=0
  for id in $(jq -r '.[]|select(.depends_on!="")|.id' "$PLAN"); do
    num=$(jq -r --arg id "$id" '.[$id] // empty' "$TMP/idmap.json")
    [ -n "$num" ] || continue
    render_body "$id" >"$TMP/new.md"
    gh issue view "$num" --repo "$REPO" --json body -q .body >"$TMP/old.md"
    # $(...) drops trailing newlines, so a trailing blank line GitHub keeps is not a difference
    if [ "$(tr -d '\r' <"$TMP/old.md")" != "$(cat "$TMP/new.md")" ]; then
      if [ "$DRY" = 1 ]; then echo "would update #$num [$id]"; else
        gh issue edit "$num" --repo "$REPO" --body-file "$TMP/new.md" >/dev/null
        echo "updated #$num [$id]"
      fi
      n=$((n + 1))
    fi
  done
  echo "links: $n issue(s) changed"
  exit 0
fi

# ---- project and field ids -----------------------------------------------------------------------
PID=$(gh project view "$PROJECT" --owner "$OWNER" --format json --jq .id)
gh project field-list "$PROJECT" --owner "$OWNER" --format json >"$TMP/fields.json"
field_id() { jq -r --arg n "$1" '.fields[]|select(.name==$n)|.id' "$TMP/fields.json"; }
option_id() { jq -r --arg n "$1" --arg o "$2" '.fields[]|select(.name==$n)|.options[]?|select(.name==$o)|.id' "$TMP/fields.json"; }

# Priority is an organization Issue field (Urgent/High/Medium/Low): P0 -> High, P1 -> Medium, P2 -> Low.
# The P0/P1/P2 labels are kept too. If the API refuses, the labels are the fallback (board filter label:P0).
gh api graphql -f query='query($o:String!){organization(login:$o){issueFields(first:20){nodes{... on IssueFieldSingleSelect{id name options{id name}}}}}}' \
  -f o="$OWNER" >"$TMP/orgfields.json"
PRIO_FIELD=$(jq -r '.data.organization.issueFields.nodes[]|select(.name=="Priority")|.id' "$TMP/orgfields.json")
prio_option() { # P0|P1|P2 -> option id
  local n; case "$1" in P0) n=High;; P1) n=Medium;; P2) n=Low;; *) return 0;; esac
  jq -r --arg n "$n" '.data.organization.issueFields.nodes[]|select(.name=="Priority")|.options[]|select(.name==$n)|.id' "$TMP/orgfields.json"
}
PRIO_FAILED=0
# Start date and Target date are organization Issue fields too (IssueFieldDate), set with setIssueFieldValue.
gh api graphql -f query='query($o:String!){organization(login:$o){issueFields(first:20){nodes{... on IssueFieldDate{id name} ... on IssueFieldSingleSelect{id name options{id name}}}}}}' \
  -f o="$OWNER" >"$TMP/orgall.json"
issue_field_id() { jq -r --arg n "$1" '.data.organization.issueFields.nodes[]|select(.name==$n)|.id' "$TMP/orgall.json"; }
set_issue_fields() { # issue url, P0|P1|P2, YYYY-MM-DD  -> Priority + Start date + Target date in one call
  local nid opt sd td fields
  opt=$(prio_option "$2"); sd=$(issue_field_id "Start date"); td=$(issue_field_id "Target date")
  nid=$(gh issue view "$1" --json id -q .id)
  fields=$(jq -nc --arg pf "$PRIO_FIELD" --arg po "$opt" --arg sd "$sd" --arg td "$td" --arg d "$3" '
    [ (if $pf != "" and $po != "" then {fieldId:$pf,singleSelectOptionId:$po} else empty end),
      (if $sd != "" then {fieldId:$sd,dateValue:$d} else empty end),
      (if $td != "" then {fieldId:$td,dateValue:$d} else empty end) ]')
  if ! gh api graphql --input - >/dev/null 2>"$TMP/err" < <(jq -nc --arg i "$nid" --argjson f "$fields" \
      '{query:"mutation($i:ID!,$f:[IssueFieldCreateOrUpdateInput!]!){setIssueFieldValue(input:{issueId:$i,issueFields:$f}){issue{id}}}",variables:{i:$i,f:$f}}'); then
    echo "  warn: issue fields not set ($(head -c 160 "$TMP/err"))" >&2
    PRIO_FAILED=$((PRIO_FAILED + 1))
  fi
}

set_select() { # field, option name, item id
  local f o
  f=$(field_id "$1"); o=$(option_id "$1" "$2")
  if [ -z "$f" ] || [ -z "$o" ]; then echo "  warn: no option '$2' on field '$1', not set" >&2; return 0; fi
  gh project item-edit --id "$3" --project-id "$PID" --field-id "$f" --single-select-option-id "$o" >/dev/null
}
set_number() { gh project item-edit --id "$3" --project-id "$PID" --field-id "$(field_id "$1")" --number "$2" >/dev/null; }

# "Dec 14" -> 2026-12-14, "Jan 3" -> 2027-01-03
iso_date() {
  case "$1" in
    Dec\ *) printf '2026-12-%02d' "${1#Dec }" ;;
    Jan\ *) printf '2027-01-%02d' "${1#Jan }" ;;
    *) echo "bad day: $1" >&2; return 1 ;;
  esac
}

# board item id of an issue url (adds it when missing; the board may have auto-added it already)
board_item() {
  local nid
  if item=$(gh project item-add "$PROJECT" --owner "$OWNER" --url "$1" --format json --jq .id 2>/dev/null); then return 0; fi
  nid=$(gh issue view "$1" --json id -q .id)
  item=$(gh api graphql -f query='query($i:ID!){node(id:$i){... on Issue{projectItems(first:20){nodes{id project{number}}}}}}' -f i="$nid" \
    --jq ".data.node.projectItems.nodes[]|select(.project.number==$PROJECT)|.id")
}
# set every board field of one item (args: item sprint tier owner size feature prio day url)
apply_fields() {
  set_select Sprint "$2" "$1"; set_select Tier "$3" "$1"; set_select Owner "$4" "$1"; set_select Size "$5" "$1"
  [ -z "$6" ] || set_select Feature "$6" "$1"
  set_select Status "$([ "$2" = S0 ] && echo Ready || echo Backlog)" "$1"
  set_issue_fields "$9" "$7" "$(iso_date "$8")"
  set_number Estimate "$(case $5 in S) echo 1;; M) echo 2;; L) echo 3;; esac)" "$1"
}
# issues already on the board with a Sprint value are complete; others get repaired
gh project item-list "$PROJECT" --owner "$OWNER" --format json --limit 1000 \
  --jq '[.items[]|select(.content.type=="Issue" and .sprint!=null)|.content.number]' >"$TMP/complete.json"

created=0; skipped=0; repaired=0; seen=0
while IFS= read -r row; do
  id=$(jq -r .id <<<"$row"); title=$(jq -r .title <<<"$row")
  sprint=$(jq -r .sprint <<<"$row")
  [ "$SPRINT" = all ] || [ "$sprint" = "$SPRINT" ] || continue
  seen=$((seen + 1)); [ "$seen" -le "$LIMIT" ] || break

  owner=$(jq -r .owner <<<"$row"); prio=$(jq -r .priority <<<"$row"); tier=$(jq -r .tier <<<"$row")
  size=$(jq -r .size <<<"$row"); layer=$(jq -r .layer <<<"$row"); day=$(jq -r .day <<<"$row")
  feature=$(jq -r .feature <<<"$row")
  labels="owner:$(tr '[:upper:]' '[:lower:]' <<<"$owner"),sprint:$sprint,$prio,tier-${tier#Tier },layer:$(tr '[:upper:]' '[:lower:]' <<<"$layer")"

  if jq -e --arg id "$id" 'has($id)' "$TMP/idmap.json" >/dev/null; then
    num=$(jq -r --arg id "$id" '.[$id]' "$TMP/idmap.json")
    if [ "$DRY" = 0 ] && ! jq -e --argjson n "$num" 'index($n)' "$TMP/complete.json" >/dev/null; then
      url="https://github.com/$REPO/issues/$num"
      board_item "$url"
      apply_fields "$item" "$sprint" "$tier" "$owner" "$size" "$feature" "$prio" "$day" "$url"
      echo "repair #$num [$id] (was missing board fields)"; repaired=$((repaired + 1)); continue
    fi
    echo "skip   [$id] already exists as #$num"
    skipped=$((skipped + 1)); continue
  fi

  render_body "$id" >"$TMP/body.md"
  if [ "$DRY" = 1 ]; then
    printf '\n=== %s\nlabels: %s\nfields: Sprint=%s Priority=%s(%s) Tier=%s Owner=%s Size=%s Estimate=%s Start/Target=%s Status=%s Feature=%s\n' \
      "$title" "$labels" "$sprint" "$prio" "$(case $prio in P0) echo High;; P1) echo Medium;; P2) echo Low;; esac)" "$tier" "$owner" "$size" \
      "$(case $size in S) echo 1;; M) echo 2;; L) echo 3;; esac)" "$(iso_date "$day")" \
      "$([ "$sprint" = S0 ] && echo Ready || echo Backlog)" "${feature:-none}"
    cat "$TMP/body.md"
    continue
  fi

  case "$owner" in Yasser) assignee=yasserbraidy;; Layla) assignee=LaylaAbboud02;; Ali) assignee=alihammoud17;; *) assignee="";; esac
  url=$(gh issue create --repo "$REPO" --title "$title" --label "$labels" --body-file "$TMP/body.md" ${assignee:+--assignee "$assignee"})
  num="${url##*/}"
  jq --arg id "$id" --argjson n "$num" '. + {($id): $n}' "$TMP/idmap.json" >"$TMP/idmap.new" && mv "$TMP/idmap.new" "$TMP/idmap.json"
  board_item "$url"
  apply_fields "$item" "$sprint" "$tier" "$owner" "$size" "$feature" "$prio" "$day" "$url"

  echo "create #$num [$id]"
  created=$((created + 1))
  sleep 1
done < <(jq -c '.[]' "$PLAN")

echo "done: created=$created repaired=$repaired skipped=$skipped"
[ "$PRIO_FAILED" = 0 ] || echo "Priority was not set on $PRIO_FAILED issue(s): bulk-set it on the board by filtering label:P0 / label:P1 / label:P2"
