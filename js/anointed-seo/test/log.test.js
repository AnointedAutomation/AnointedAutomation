// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { test } from "node:test";
import assert from "node:assert/strict";
import { logError, logWarning, resetLogger, setLogger } from "../src/log.js";
import { createLogger } from "../src/index.js";

/** Proves the sink receives the level, id, message and cause of a warning and of an error. */
test("setLogger_routesWarningAndError", () => {
  const lines = [];
  setLogger((level, id, message, cause) => lines.push([level, id, message, cause]));
  try {
    const cause = new Error("boom");
    logWarning("a.b", "warned", cause);
    logError("c.d", "failed", cause);
    assert.deepEqual(lines, [["warning", "a.b", "warned", cause], ["error", "c.d", "failed", cause]]);
  } finally {
    resetLogger();
  }
});

/** Proves a sink that is not a function is refused. */
test("setLogger_rejectsNonFunction", () => {
  assert.throws(() => setLogger("console"), TypeError);
});

/** Proves the package root exports createLogger, as index.d.ts and llms.txt declare. */
test("rootEntry_exportsCreateLogger", () => {
  assert.equal(typeof createLogger, "function");
  assert.equal(typeof createLogger("probe").logWarning, "function");
});

/** Proves resetLogger puts the console sink back, so the next warning reaches console.warn once. */
test("resetLogger_restoresConsoleSink", (t) => {
  const warn = t.mock.method(console, "warn", () => {});
  setLogger(() => {});
  resetLogger();
  logWarning("a.b", "warned", new Error("boom"));
  assert.equal(warn.mock.callCount(), 1);
});
