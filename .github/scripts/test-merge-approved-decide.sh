#!/usr/bin/env bash
# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-12-30 Jesus is King ✝️
# Tests merge-approved-decide.sh against fixed pull request, review and check fixtures.
# Usage: .github/scripts/test-merge-approved-decide.sh
set -euo pipefail

decide="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/merge-approved-decide.sh"
head=aaaa1111
old=bbbb2222
now=$(date -u -d '2026-12-30T12:00:00Z' +%s)
failures=0
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT

review() { # login state submitted_at sha first_line
  jq -n --arg u "$1" --arg s "$2" --arg t "$3" --arg sha "$4" --arg l "$5" \
    '{user: {login: $u}, state: $s, submitted_at: $t, body: ($l + "\n\nfindings\n<!-- catbug-review sha=" + $sha + " -->")}'
}
approve() { review EmpressCatbug APPROVED "$1" "$2" "✅ Claude review: approved"; }
changes() { review EmpressCatbug CHANGES_REQUESTED "$1" "$2" "❌ Claude review: changes requested"; }
check() { jq -n --arg n "$1" --arg b "$2" --arg w "$3" '{name: $n, bucket: $b, workflow: $w}'; }

# case name, expected prefix, then: reviews json, checks json, draft, labels json, commits, [head of the pr document]
# The documents reach the script as files, written with the printf builtin, so their size is not limited.
run_case() {
  local name=$1 expected=$2 reviews=$3 checks=$4 draft=$5 labels=$6 commits=$7 pr_head=${8-$head} got
  printf '%s' "$reviews" > "$tmp/reviews.json"
  printf '%s' "$checks" > "$tmp/checks.json"
  jq -n --argjson d "$draft" --argjson l "$labels" --argjson n "$commits" --arg head "$pr_head" \
    '{head: {sha: $head}, base: {ref: "develop"}, draft: $d, labels: ($l | map({name: .})), commits: $n}' > "$tmp/pr.json"
  got=$("$decide" EmpressCatbug "$now" 300 "$head" "$tmp/pr.json" "$tmp/reviews.json" "$tmp/checks.json")
  if [[ "$got" == "$expected"* ]]; then
    echo "ok   $name: $got"
  else
    echo "FAIL $name: expected '$expected...', got '$got'"
    failures=$((failures + 1))
  fi
}

green=$(jq -s . <(check build pass 'Build and Test') <(check CodeQL pass 'CodeQL Analysis') <(check merge fail 'Merge approved into develop'))
approved=$(jq -s . <(approve 2026-12-30T11:00:00Z "$head"))

run_case "approved on current head, several commits" "merge squash" "$approved" "$green" false '[]' 3
run_case "approved on current head, one commit" "merge merge" "$approved" "$green" false '[]' 1
run_case "approved on an older head only" "skip no review by EmpressCatbug" \
  "$(jq -s . <(approve 2026-12-30T11:00:00Z "$old"))" "$green" false '[]' 2
run_case "changes requested after approval on the same head" "skip latest review by EmpressCatbug on head $head is not an approval" \
  "$(jq -s . <(approve 2026-12-30T11:00:00Z "$head") <(changes 2026-12-30T11:10:00Z "$head"))" "$green" false '[]' 2
run_case "approval from another account" "skip no review by EmpressCatbug" \
  "$(jq -s . <(review roku674 APPROVED 2026-12-30T11:00:00Z "$head" "✅ Claude review: approved"))" "$green" false '[]' 2
run_case "old claude-review marker" "skip no review by EmpressCatbug" \
  "$(jq -n --arg h "$head" '[{user: {login: "EmpressCatbug"}, state: "APPROVED", submitted_at: "2026-12-30T11:00:00Z", body: ("✅ Claude review: approved\n<!-- claude-review sha=" + $h + " -->")}]')" "$green" false '[]' 2
run_case "draft" "skip draft" "$approved" "$green" true '[]' 2
run_case "on-hold label" "skip labeled on-hold" "$approved" "$green" false '["bug","on-hold"]' 2
run_case "needs-owner label" "skip labeled needs-owner" "$approved" "$green" false '["needs-owner"]' 2
run_case "failing check" "skip checks not green (CodeQL=fail)" "$approved" \
  "$(jq -s . <(check build pass 'Build and Test') <(check CodeQL fail 'CodeQL Analysis'))" false '[]' 2
run_case "pending check" "skip checks not green (build=pending)" "$approved" \
  "$(jq -s . <(check build pending 'Build and Test') <(check CodeQL pass 'CodeQL Analysis'))" false '[]' 2
run_case "fresh approval waits" "wait 125" "$(jq -s . <(approve 2026-12-30T11:57:00Z "$head"))" "$green" false '[]' 2
run_case "dismissed approval does not count" "skip no review by EmpressCatbug" \
  "$(jq -s . <(review EmpressCatbug DISMISSED 2026-12-30T11:00:00Z "$head" "✅ Claude review: approved"))" "$green" false '[]' 2
run_case "body text with shell syntax stays data" "merge squash" \
  "$(jq -s . <(review EmpressCatbug APPROVED 2026-12-30T11:00:00Z "$head" '✅ Claude review: approved $(touch /tmp/pwned) `id`'))" "$green" false '[]' 2

run_case "approval posted as a comment on the reviewer's own pull request" "merge squash" \
  "$(jq -s . <(review EmpressCatbug COMMENTED 2026-12-30T11:00:00Z "$head" "✅ Claude review: approved"))" "$green" false '[]' 2
run_case "head moved after the caller read it" "skip head moved from $head to $old" \
  "$(jq -s . <(approve 2026-12-30T11:00:00Z "$old"))" "$green" false '[]' 2 "$old"
run_case "review without a body" "skip no review by EmpressCatbug" \
  "$(jq -n '[{user: {login: "EmpressCatbug"}, state: "APPROVED", submitted_at: "2026-12-30T11:00:00Z", body: null}]')" "$green" false '[]' 2
run_case "review from a deleted account" "skip no review by EmpressCatbug" \
  "$(jq -s '[.[] | .user = null]' <<< "$(approve 2026-12-30T11:00:00Z "$head")")" "$green" false '[]' 2
run_case "no labels, review from a deleted account beside the approval" "merge squash" \
  "$(jq '. + [{user: null, state: "COMMENTED", submitted_at: "2026-12-30T11:30:00Z", body: null}]' <<< "$approved")" "$green" false '[]' 2
nocodeql="skip no CodeQL check reported on this head"
run_case "empty check list" "$nocodeql" "$approved" '[]' false '[]' 2
run_case "only housekeeping checks" "$nocodeql" "$approved" \
  "$(jq -s . <(check merge pass 'Merge approved into develop') <(check promote fail 'Promote release') <(check release pending 'Weekly release PR'))" false '[]' 2
run_case "green build without CodeQL" "$nocodeql" "$approved" "$(jq -s . <(check build pass 'Build and Test'))" false '[]' 2
run_case "CodeQL skipping" "merge squash" "$approved" \
  "$(jq -s . <(check build pass 'Build and Test') <(check 'Analyze (csharp)' skipping 'CodeQL Analysis'))" false '[]' 2
run_case "missing approval is named before missing checks" "skip no review by EmpressCatbug" '[]' '[]' false '[]' 2
crafted=$(check $'x\r\n::error::injected ##[error]injected' fail 'CI')
run_case "crafted check name stays on one line" "skip checks not green (x ::error::injected ## [error]injected=fail)" \
  "$approved" "$(jq -s . <<< "$crafted")" false '[]' 2
big=$(jq -n --arg h "$head" '[range(200) | {user: {login: "EmpressCatbug"}, state: "APPROVED", submitted_at: "2026-12-30T11:00:00Z", body: ("✅ Claude review: approved\n" + ("x" * 1000) + "\n<!-- catbug-review sha=" + $h + " -->")}]')
if [ "${#big}" -le 131072 ]; then
  echo "FAIL the large review list is only ${#big} characters"
  failures=$((failures + 1))
fi
run_case "review list over 128 KiB" "merge squash" "$big" "$green" false '[]' 2

if [ "$failures" -ne 0 ]; then
  echo "$failures merge decision case(s) failed"
  exit 1
fi
echo "Merge decision OK"
