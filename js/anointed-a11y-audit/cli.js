#!/usr/bin/env node
// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/** The packaged command: everything lives in src/cli.js, so a test can call the same code. */

import { runA11yCli } from "./src/cli.js";

process.exitCode = await runA11yCli(process.argv.slice(2));
