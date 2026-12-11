// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import test from "node:test";
import { fileURLToPath } from "node:url";

const cliPath = fileURLToPath(new URL("../cli.js", import.meta.url));

// Proves --help prints the usage to standard output and exits 0.
test("--help exits 0 and prints the usage to stdout", () => {
  const result = spawnSync(process.execPath, [cliPath, "--help"], { encoding: "utf8" });

  assert.equal(result.status, 0);
  assert.match(result.stdout, /Usage: anointed-deliverability/);
});

// Proves an unknown argument prints the usage to standard error and exits 2.
test("--bogus exits 2 and prints the usage to stderr", () => {
  const result = spawnSync(process.execPath, [cliPath, "--bogus"], { encoding: "utf8" });

  assert.equal(result.status, 2);
  assert.match(result.stderr, /Usage: anointed-deliverability/);
});

// Proves no arguments is a usage error, not a silent success.
test("no arguments exits 2", () => {
  const result = spawnSync(process.execPath, [cliPath], { encoding: "utf8" });

  assert.equal(result.status, 2);
});
