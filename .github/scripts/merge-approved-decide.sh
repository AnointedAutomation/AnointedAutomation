#!/usr/bin/env bash
# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-12-30 Jesus is King ✝️
# Decides whether merge-approved-develop.yml may merge one pull request. Reads one JSON object on stdin:
#   { "reviewer": "<login>", "now": <epoch seconds>, "min_age": <seconds>,
#     "pr": <GET pulls/N>, "reviews": [<GET pulls/N/reviews>], "checks": [<gh pr checks --json name,bucket,workflow>] }
# and prints exactly one line:
#   merge squash | merge merge       every condition holds (several commits: squash, one commit: normal merge)
#   wait <seconds>                   the approval on the current head is younger than min_age
#   skip <reason>                    a condition is not met; the reason names it
# All PR text (titles, bodies, review bodies) stays inside jq as data and is never evaluated by a shell.
# Usage: merge-approved-decide.sh < input.json
set -euo pipefail

jq -r '
  . as $in
  | ($in.pr.head.sha) as $head
  | ("<!-- catbug-review sha=" + $head + " -->") as $marker
  | [$in.reviews[]
      | select(.user.login == $in.reviewer and .state != "DISMISSED" and .submitted_at != null
               and (.body | contains($marker)))]
  | sort_by(.submitted_at) | last as $latest
  | ([$in.pr.labels[].name] | map(select(. == "on-hold" or . == "needs-owner"))) as $held
  | [$in.checks[]
      | select(.workflow != "Merge approved into develop" and .workflow != "Promote release" and .workflow != "Weekly release PR")
      | select(.bucket != "pass" and .bucket != "skipping")
      | "\(.name)=\(.bucket)"] as $not_green
  | if $in.pr.base.ref != "develop" then "skip base is \($in.pr.base.ref), not develop"
    elif $in.pr.draft != false then "skip draft"
    elif ($held | length) > 0 then "skip labeled \($held | join(", "))"
    elif $latest == null then "skip no review by \($in.reviewer) with the marker for head \($head)"
    elif (($latest.body | split("\n")[0]) | startswith("✅ Claude review: approved") | not) then
      "skip latest review by \($in.reviewer) on head \($head) is not an approval (\($latest.state))"
    elif ($in.now - ($latest.submitted_at | fromdateiso8601)) < $in.min_age then
      "wait \($in.min_age - ($in.now - ($latest.submitted_at | fromdateiso8601)) + 5)"
    elif ($not_green | length) > 0 then "skip checks not green (\($not_green | join(", ")))"
    elif $in.pr.commits > 1 then "merge squash"
    else "merge merge"
    end
'
