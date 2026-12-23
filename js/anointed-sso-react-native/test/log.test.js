// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// The logger is required: the kit runs on the device, so it has no console sink and refuses to run without one.
import { afterEach, test } from "node:test";
import assert from "node:assert/strict";
import { markReported, resetLogger, setLogger, wasReported } from "../src/log.js";
import { createAnointedSignIn } from "../src/signIn.js";
import { createLinkingOpener } from "../src/openers.js";
import { httpsCallback } from "../src/request.js";

const START = "https://api.yourapp.com/auth/anointed/start";

afterEach(() => resetLogger());

/** Proves a sign-in cannot be created before the app sets a sink. */
test("createAnointedSignIn_withoutLogger_throwsConfig", () => {
  assert.throws(
    () => createAnointedSignIn({ start: START, callback: httpsCallback("a.com", "/d"), opener: async () => ({}) }),
    (error) => error.code === "config" && /setLogger/.test(error.message),
  );
});

/** Proves the Linking opener cannot be created before the app sets a sink. */
test("createLinkingOpener_withoutLogger_throwsConfig", () => {
  const linking = { openURL: async () => {}, addEventListener: () => ({ remove() {} }) };
  assert.throws(() => createLinkingOpener(linking), (error) => error.code === "config");
});

/**
 * Proves an opener that throws is logged once at error level and then raised as a presentation error, marked as reported
 * so the hook above it does not log the same failure a second time.
 */
test("signIn_presentationFailure_logsErrorThenThrows", async () => {
  const lines = [];
  setLogger((level, id, message, cause) => lines.push({ level, id, message, cause }));
  const failure = new Error("browser unavailable");
  const { signIn } = createAnointedSignIn({
    start: START,
    callback: httpsCallback("a.com", "/d"),
    opener: async () => {
      throw failure;
    },
  });

  await assert.rejects(signIn(), (error) => error.code === "presentation" && wasReported(error));

  assert.equal(lines.length, 1);
  assert.equal(lines[0].level, "error");
  assert.equal(lines[0].cause, failure);
});

/** Proves only objects can be marked, and an unmarked or null value reads as not yet logged. */
test("markReported_marksObjectsOnly", () => {
  const error = new Error("x");
  assert.equal(wasReported(error), false);
  assert.equal(wasReported(null), false);
  assert.equal(markReported(error), error);
  assert.equal(wasReported(error), true);
  assert.equal(markReported("text"), "text");
  assert.equal(wasReported("text"), false);
});
