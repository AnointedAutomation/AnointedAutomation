#!/usr/bin/env bash
# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
#
# Audits the example site and prints the plain-language text report. Run it from anywhere:
#   examples/a11y-audit/static-site/run.sh
#
# Exit code 0 means the gate passed with no new problem. Exit code 1 means it found a problem, which is expected here:
# the three pages carry known failures on purpose.

set -euo pipefail
cd "$(dirname "$0")"

# The kit imports its sibling package by its published name, so link the copy in this repository first. The script does
# nothing when the link already exists.
node ../../../js/anointed-a11y-audit/scripts/link-sibling.mjs

node audit-pages.mjs
