// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import test from "node:test";
import { fileURLToPath } from "node:url";
import * as api from "../src/index.js";

const packageName = "@anointedautomation/anointed-deliverability";
const packageJson = JSON.parse(readFileSync(fileURLToPath(new URL("../package.json", import.meta.url)), "utf8"));
const llmsJson = JSON.parse(readFileSync(fileURLToPath(new URL("../../../llms.json", import.meta.url)), "utf8"));

// Proves the npm manifest keeps the skeleton contract: the anointed-deliverability bin, no dependencies, the Node 20
// floor and the test script the issue fixes.
test("package.json keeps the skeleton contract", () => {
  assert.equal(packageJson.bin["anointed-deliverability"], "./cli.js");
  assert.equal(packageJson.dependencies, undefined);
  assert.equal(packageJson.engines.node, ">=20");
  assert.equal(packageJson.scripts.test, "node --test test/*.test.js");
  assert.equal(packageJson.exports["."].default, "./src/index.js");
});

// Proves llms.json lists the npm package at the version in package.json, so the AI-facing index cannot name an old
// skeleton release.
test("llms.json version matches package.json", () => {
  const entry = llmsJson.jsPackages.find((candidate) => candidate.id === packageName);

  assert.ok(entry, `llms.json must list ${packageName}`);
  assert.equal(entry.version, packageJson.version);
  assert.deepEqual(entry.dependencies, []);
  assert.equal(entry.published, false);
});

// Proves every key export in llms.json is a real export of src/index.js, so the index cannot name a function the
// package does not ship (assertDnsResolver was listed for a release that never had it).
test("llms.json key exports match the package exports", () => {
  const entry = llmsJson.jsPackages.find((candidate) => candidate.id === packageName);
  const exported = Object.keys(api).sort();

  assert.ok(entry, `llms.json must list ${packageName}`);
  assert.deepEqual([...entry.keyExports].sort(), exported);
});

// Proves llms.txt and llms.md name every export too, so both readable indexes describe the same public surface as
// llms.json.
test("llms.txt and llms.md name every export", () => {
  const files = [
    readFileSync(fileURLToPath(new URL("../../../llms.txt", import.meta.url)), "utf8"),
    readFileSync(fileURLToPath(new URL("../../../llms.md", import.meta.url)), "utf8"),
  ];

  for (const text of files) {
    assert.ok(text.includes(packageName), `the index must name ${packageName}`);
    for (const name of Object.keys(api)) {
      assert.ok(text.includes(name), `the index must name ${name}`);
    }
  }
});
