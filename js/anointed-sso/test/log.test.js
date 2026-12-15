// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { test } from "node:test";
import assert from "node:assert/strict";
import { logError, logWarning, markReported, resetLogger, setLogger, wasReported, withoutMessage } from "../src/log.js";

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

/** Proves resetLogger puts the console sink back, so the next warning reaches console.warn once. */
test("resetLogger_restoresConsoleSink", (t) => {
  const warn = t.mock.method(console, "warn", () => {});
  setLogger(() => {});
  resetLogger();
  logWarning("a.b", "warned", new Error("boom"));
  assert.equal(warn.mock.callCount(), 1);
});

/** Proves withoutMessage keeps the type of the error and drops the message that can quote a secret. */
test("withoutMessage_keepsTheTypeAndDropsTheMessage", () => {
  const safe = withoutMessage(new SyntaxError("Unexpected token s in JSON: secret-token"));
  assert.ok(safe instanceof Error);
  assert.equal(safe.name, "SyntaxError");
  assert.doesNotMatch(safe.message, /secret-token/);
  assert.equal(withoutMessage("text").name, "NonError");
});

/** Proves only objects can be marked, and an unmarked error reads as not yet logged. */
test("markReported_marksObjectsOnly", () => {
  const error = new Error("x");
  assert.equal(wasReported(error), false);
  assert.equal(markReported(error), error);
  assert.equal(wasReported(error), true);
  assert.equal(markReported("text"), "text");
  assert.equal(wasReported("text"), false);
});
