// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Shared contract for markReported/wasReported: only objects can be marked, and an unmarked or non-object value reads
 * as not yet logged. Kept in one place so the sso and react-native kits do not duplicate the scenario.
 * @param {import("node:assert/strict").Assertions} assert The node:test assertions.
 * @param {(error: unknown) => unknown} markReported The markReported function under test.
 * @param {(error: unknown) => boolean} wasReported The wasReported function under test.
 * @returns {void}
 */
export function assertMarkReportedContract({ assert, markReported, wasReported }) {
  const error = new Error("x");
  assert.equal(wasReported(error), false);
  assert.equal(markReported(error), error);
  assert.equal(wasReported(error), true);
  assert.equal(markReported("text"), "text");
  assert.equal(wasReported("text"), false);
}
