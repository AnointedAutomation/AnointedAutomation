// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import test from "node:test";
import { fileURLToPath } from "node:url";

const CLI = fileURLToPath(new URL("../cli.js", import.meta.url));
const MALFORMED = fileURLToPath(new URL("./fixtures/axe/malformed.json", import.meta.url));
const SINGLE = fileURLToPath(new URL("./fixtures/axe/single.json", import.meta.url));

// Proves a malformed axe results file fails with exit code 2 and names the file, so a typo cannot pass.
test("MalformedFile_Exit2", () => {
  const result = spawnSync(process.execPath, [CLI, "https://example.com/", "--axe-results", MALFORMED], { encoding: "utf8" });

  assert.equal(result.status, 2, result.stderr);
  assert.match(result.stderr, /malformed\.json/);
  assert.match(result.stderr, /not valid JSON/);
});

// Proves a valid axe results file puts its finding in the JSON report; loopback is blocked before any network read.
test("ValidFile_FindingInJson", () => {
  const result = spawnSync(
    process.execPath,
    [CLI, "http://127.0.0.1/", "--axe-results", SINGLE, "--format", "json", "--fail-under", "10"],
    { encoding: "utf8", timeout: 60000 },
  );

  assert.equal(result.status, 0, result.stderr);
  assert.match(result.stdout, /"ruleId": "axe\/color-contrast"/);
  assert.match(result.stdout, /"source": "axe"/);
});
