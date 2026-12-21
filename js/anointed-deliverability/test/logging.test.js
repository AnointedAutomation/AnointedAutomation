// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { test } from "node:test";
import assert from "node:assert/strict";
import { logError, logWarning } from "../src/logging.js";

/** Proves a warning with a caught Error ends with its name and message and carries the stable code. */
test("logWarning_withCause_emitsNameAndMessage", async () => {
  const emitted = new Promise((resolve) => process.once("warning", resolve));

  logWarning("The table is bad", new TypeError("bad"));

  const warning = await emitted;
  assert.equal(warning.code, "DELIVERABILITY");
  assert.ok(warning.message.endsWith("(TypeError: bad)"), warning.message);
});

/** Proves a warning without a cause is the message alone. */
test("logError_withoutCause_emitsMessageOnly", async () => {
  const emitted = new Promise((resolve) => process.once("warning", resolve));

  logError("The run stops");

  const warning = await emitted;
  assert.equal(warning.message, "The run stops");
});
