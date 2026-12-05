#!/usr/bin/env node
// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// The npx command: audits a local repository or one URL and exits with the report's verdict.

import { runSeoCli } from "./src/cli.js";

process.exitCode = await runSeoCli(process.argv.slice(2));
