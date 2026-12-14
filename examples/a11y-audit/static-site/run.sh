#!/usr/bin/env bash
# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
#
# Serves this folder on http://localhost:8080/ and runs the CLI on it, as #859 fixes the script. Run it from anywhere:
#   examples/a11y-audit/static-site/run.sh
#
# The crawler refuses a loopback host on every hop, so this run reports that it read no page and exits 1. That is the
# tool working as designed; `audit-files.sh` shows the same pages audited offline, with a full report.
#
# The #859 spec writes `--pages` in this command. The npm CLI has no `--pages` flag (it exits 2 on it), and the crawl
# reads the start page and its links already, so the script leaves the flag out.

set -euo pipefail
cd "$(dirname "$0")"

# The kit imports its sibling package by its published name, so link the copy in this repository first.
node ../../../js/anointed-a11y-audit/scripts/link-sibling.mjs

python3 -m http.server 8080 >/dev/null 2>&1 &
SERVER=$!
trap 'kill "$SERVER" 2>/dev/null || true' EXIT
sleep 1

echo "Serving this folder on http://localhost:8080/."
set +e
node ../../../js/anointed-a11y-audit/cli.js http://localhost:8080/ --format text
STATUS=$?
set -e

echo
echo "Exit code $STATUS: the guard refused the loopback host, so the gate failed without reading a page."
echo "Run audit-files.sh to audit the same three pages offline."
exit "$STATUS"
