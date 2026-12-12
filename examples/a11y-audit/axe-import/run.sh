#!/usr/bin/env bash
# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
#
# Serves the static site example on http://localhost:8080/ and runs the CLI with the checked-in axe-core result, as #859
# fixes the script. Run it from anywhere:
#   examples/a11y-audit/axe-import/run.sh
#
# The crawler refuses a loopback host, so the page cannot be read and the gate exits 1. The imported axe-core findings
# still land in the report, because the merge matches them to the page by URL.

set -euo pipefail
cd "$(dirname "$0")"

node ../../../js/anointed-a11y-audit/scripts/link-sibling.mjs

python3 -m http.server 8080 --directory ../static-site >/dev/null 2>&1 &
SERVER=$!
trap 'kill "$SERVER" 2>/dev/null || true' EXIT
sleep 1

echo "Serving examples/a11y-audit/static-site on http://localhost:8080/."
set +e
node ../../../js/anointed-a11y-audit/cli.js http://localhost:8080/ --axe-results axe-home.json --format text
STATUS=$?
set -e

echo
echo "Exit code $STATUS: the guard refused the loopback host, and the axe-core findings were merged into the report."
echo "Run merge-report.mjs to audit the same page offline with the same axe-core file."
exit "$STATUS"
