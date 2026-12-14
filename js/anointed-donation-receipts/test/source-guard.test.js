// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import { readdirSync, readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";

// Covers #827: the receipt output path reads no machine clock, no random value and no machine-dependent text, so the
// same inputs always produce the same receipt. Every test carries the name of its .NET twin in SourceGuardTests, in
// lower-case words.

const SOURCE_ROOT = new URL("../src/", import.meta.url);

const FORBIDDEN = Object.freeze([
  "Date.now",
  "new Date()",
  "Math.random",
  "toLocaleString",
  "localeCompare",
]);

/**
 * Every JavaScript file of the package source, sorted by name.
 *
 * @returns {string[]} The file names.
 */
function sourceFiles() {
  return readdirSync(SOURCE_ROOT)
    .filter((name) => name.endsWith(".js"))
    .sort();
}

/**
 * Proves no source file reads the machine clock, creates a random value or lets the machine locale decide text, so a
 * receipt is the same on every host and every run.
 */
test("source has no clock or random", () => {
  const files = sourceFiles();

  assert.notEqual(files.length, 0, "The guard found no source file to read.");

  const offenders = [];
  for (const name of files) {
    const path = new URL(name, SOURCE_ROOT);
    const text = readFileSync(path, "utf8");
    for (const forbidden of FORBIDDEN) {
      if (text.includes(forbidden)) {
        offenders.push(`${fileURLToPath(path)} uses ${forbidden}.`);
      }
    }
  }

  assert.deepEqual(offenders, []);
});

/**
 * Proves the guard found the real source folder and not an empty directory, so a passing guard above means something.
 */
test("package directory exists", () => {
  const files = sourceFiles();

  assert.ok(files.includes("rules.js"), "The source folder holds no rules.js.");
  assert.ok(files.includes("receipts.js"), "The source folder holds no receipts.js.");
  assert.ok(files.includes("households.js"), "The source folder holds no households.js.");
  assert.ok(files.includes("money.js"), "The source folder holds no money.js.");
  assert.ok(files.includes("index.js"), "The source folder holds no index.js.");
});
