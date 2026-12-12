// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { test } from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import * as kit from "../src/index.js";

const readme = readFileSync(new URL("../README.md", import.meta.url), "utf8");

/**
 * Proves the README carries the witness line every Anointed README starts with, so an edit cannot drop it unseen.
 */
test("readme second line is Jesus is King", () => {
  assert.equal(readme.split("\n")[1], "Jesus is King ✝️");
});

/**
 * Proves the README names every export the package publishes, so a reader can find the whole API in one place and a
 * rename cannot leave the documentation behind.
 */
test("readme names every export", () => {
  for (const name of Object.keys(kit)) {
    assert.ok(readme.includes(name), `README does not name ${name}`);
  }
});
