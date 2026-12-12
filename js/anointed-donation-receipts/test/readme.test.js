// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import * as api from "../src/index.js";

const readme = readFileSync(new URL("../README.md", import.meta.url), "utf8");

/**
 * Proves the README carries the project line as its second line, like every README in the repository.
 */
test("readme second line is Jesus is King", () => {
  const lines = readme.split("\n");

  assert.ok(lines.length > 1);
  assert.equal(lines[0], "# @anointedautomation/anointed-donation-receipts");
  assert.equal(lines[1], "Jesus is King ✝️");
});

/**
 * Proves the README names every export of the package, so a reader can find the whole API in one place.
 */
test("readme names every export", () => {
  const names = Object.keys(api);

  assert.ok(names.length > 20, "the package exports fewer names than expected");
  for (const name of names) {
    assert.ok(readme.includes(name), `the README never names ${name}`);
  }
});
