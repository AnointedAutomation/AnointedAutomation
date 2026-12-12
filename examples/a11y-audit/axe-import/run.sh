#!/usr/bin/env bash
# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
#
# Audits the home page, merges the checked-in axe-core result and prints the plain-language text report. Run it from
# anywhere:
#   examples/a11y-audit/axe-import/run.sh
#
# Exit code 1 is expected here: the example page carries known failures on purpose.

set -euo pipefail
cd "$(dirname "$0")"

# The kit imports its sibling package by its published name, so link the copy in this repository first. The script does
# nothing when the link already exists.
node ../../../js/anointed-a11y-audit/scripts/link-sibling.mjs

node check.mjs
