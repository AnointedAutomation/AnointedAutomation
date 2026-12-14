#!/usr/bin/env bash
# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
#
# Audits the three pages of the example site from the files on disk and prints the full plain-language report. The crawl
# refuses a loopback host, so this is the route that reads the pages of a local site. Run it from anywhere:
#   examples/a11y-audit/static-site/audit-files.sh
#
# Exit code 1 is expected: the five failures on these pages are the point of the example.

set -euo pipefail
cd "$(dirname "$0")"

node ../../../js/anointed-a11y-audit/scripts/link-sibling.mjs
node audit-pages.mjs
