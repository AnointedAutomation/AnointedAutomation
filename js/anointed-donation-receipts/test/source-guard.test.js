// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import { readdirSync, readFileSync } from "node:fs";
import { join } from "node:path";
import { fileURLToPath } from "node:url";

const sourceDirectory = fileURLToPath(new URL("../src/", import.meta.url));

/**
 * The calls the output path must never make: the machine clock, an unseeded random value and a locale-dependent
 * comparison or format, all of which would make the same input render different bytes on another machine.
 */
const FORBIDDEN = ["Date.now", "new Date()", "Math.random", "toLocaleString", "localeCompare"];

/**
 * Every JavaScript file under a directory, recursively.
 *
 * @param {string} directory The directory to walk.
 * @returns {string[]} The absolute paths of the files.
 */
function sourceFiles(directory) {
  const files = [];
  for (const entry of readdirSync(directory, { withFileTypes: true })) {
    const path = join(directory, entry.name);
    if (entry.isDirectory()) {
      files.push(...sourceFiles(path));
    } else if (entry.name.endsWith(".js")) {
      files.push(path);
    }
  }
  return files;
}

/**
 * Proves the guard reads the shipped sources and not an empty folder, so it cannot pass by finding nothing.
 */
test("the source guard reads the shipped files", () => {
  const files = sourceFiles(sourceDirectory);

  assert.ok(files.length >= 7, `the guard found only ${files.length} source files`);
  assert.ok(files.some((path) => path.endsWith("index.js")));
});

/**
 * Proves no shipped source file reads the machine clock, creates an unseeded random value or formats by locale.
 */
test("no src file reads the clock, a random value or a locale", () => {
  const offenders = [];
  for (const path of sourceFiles(sourceDirectory)) {
    const text = readFileSync(path, "utf8");
    for (const token of FORBIDDEN) {
      if (text.includes(token)) {
        offenders.push(`${path} contains ${token}`);
      }
    }
  }

  assert.deepEqual(offenders, []);
});
