#!/usr/bin/env bash
# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-12-30 Jesus is King ✝️
# Decides whether merge-approved-develop.yml may merge one pull request.
# Usage: merge-approved-decide.sh <reviewer> <now epoch> <min_age seconds> <head sha> <pr.json> <reviews.json> <checks.json>
#   head sha     the commit the caller is about to merge
#   pr.json      GET pulls/N
#   reviews.json [GET pulls/N/reviews], all pages in one array
#   checks.json  [gh pr checks --json name,bucket,workflow]
# The three documents are read from files: Linux limits one command argument to 128 KiB, and review lists are larger.
# Prints exactly one line:
#   merge squash | merge merge       every condition holds (several commits: squash, one commit: normal merge)
#   wait <seconds>                   the approval on the current head is younger than min_age
#   skip <reason>                    a condition is not met; the reason names it
# A merge needs at least one check of the "CodeQL Analysis" workflow, so a head without one (for example [skip ci]) is skipped.
# All PR text (titles, bodies, review bodies, check names) stays inside jq as data and is never evaluated by a shell.
# Check names are stripped of line breaks and "##[" so that printing them cannot issue a workflow command.
set -euo pipefail

jq -rn --arg reviewer "$1" --argjson now "$2" --argjson min_age "$3" --arg head "$4" \
  --slurpfile pr "$5" --slurpfile reviews "$6" --slurpfile checks "$7" '
  if ([$pr, $reviews, $checks] | map(length)) != [1, 1, 1] then error("an input file does not hold one JSON document") else . end
  | {reviewer: $reviewer, now: $now, min_age: $min_age, pr: $pr[0], reviews: $reviews[0], checks: $checks[0]} as $in
  | ("<!-- catbug-review sha=" + $head + " -->") as $marker
  | [$in.reviews[]
      | select(.user.login == $in.reviewer and .state != "DISMISSED" and .submitted_at != null
               and .body != null and (.body | contains($marker)))]
  | sort_by(.submitted_at) | last as $latest
  | ([$in.pr.labels[].name] | map(select(. == "on-hold" or . == "needs-owner"))) as $held
  | [$in.checks[]
      | select(.workflow != "Merge approved into develop" and .workflow != "Promote release" and .workflow != "Weekly release PR")
      | select(.bucket != "pass" and .bucket != "skipping")
      | "\(.name)=\(.bucket)" | gsub("[[:cntrl:]]+"; " ") | gsub("##\\["; "## [")] as $not_green
  | if $in.pr.head.sha != $head then "skip head moved from \($head) to \($in.pr.head.sha)"
    elif $in.pr.base.ref != "develop" then "skip base is \($in.pr.base.ref), not develop"
    elif $in.pr.draft != false then "skip draft"
    elif ($held | length) > 0 then "skip labeled \($held | join(", "))"
    elif $latest == null then "skip no review by \($in.reviewer) with the marker for head \($head)"
    elif (($latest.body | split("\n")[0]) | startswith("✅ Claude review: approved") | not) then
      "skip latest review by \($in.reviewer) on head \($head) is not an approval (\($latest.state))"
    elif ($in.now - ($latest.submitted_at | fromdateiso8601)) < $in.min_age then
      "wait \($in.min_age - ($in.now - ($latest.submitted_at | fromdateiso8601)) + 5)"
    elif ($not_green | length) > 0 then "skip checks not green (\($not_green | join(", ")))"
    elif ([$in.checks[] | select(.workflow == "CodeQL Analysis")] | length) == 0 then
      "skip no CodeQL check reported on this head"
    elif $in.pr.commits > 1 then "merge squash"
    else "merge merge"
    end
'
