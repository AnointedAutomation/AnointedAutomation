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

// Proves a domain without any selector is a usage error, so DKIM is never guessed.
test("domain without selector exits 2", () => {
  const result = spawnSync(process.execPath, [cliPath, "example.com"], { encoding: "utf8" });

  assert.equal(result.status, 2);
  assert.match(result.stderr, /At least one --selector is required/);
});

// Proves an option with no value is a usage error instead of being read as the domain.
test("selector without value exits 2", () => {
  const result = spawnSync(process.execPath, [cliPath, "example.com", "--selector"], { encoding: "utf8" });

  assert.equal(result.status, 2);
  assert.match(result.stderr, /--selector needs a value/);
});

// Proves a --fail-under value above 100 is rejected, because the score cannot reach it.
test("fail-under above 100 exits 2", () => {
  const result = spawnSync(process.execPath, [cliPath, "example.com", "--selector", "selector1", "--fail-under", "200"], { encoding: "utf8" });

  assert.equal(result.status, 2);
  assert.match(result.stderr, /--fail-under must be a number from 0 to 100/);
});

// Proves the help page names every option the tool accepts, so the command shape is discoverable.
test("help lists the options", () => {
  const result = spawnSync(process.execPath, [cliPath, "--help"], { encoding: "utf8" });

  assert.match(result.stdout, /--json/);
  assert.match(result.stdout, /--fail-under/);
  assert.match(result.stdout, /--selector/);
});

// Proves a headers path that cannot be read reports a read error and not a missing file, so a permission problem is
// not disguised as a typo.
test("unreadable headers path reports a read error", () => {
  const directory = fileURLToPath(new URL(".", import.meta.url));
  const result = spawnSync(process.execPath, [cliPath, "example.com", "--selector", "selector1", "--headers", directory], { encoding: "utf8" });

  assert.equal(result.status, 2);
  assert.match(result.stderr, /could not be read/);
  assert.doesNotMatch(result.stderr, /does not exist/);
});
