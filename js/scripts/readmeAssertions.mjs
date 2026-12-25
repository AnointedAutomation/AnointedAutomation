// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Shared README check for package tests so the same contract is checked once, not copied per package. Not shipped in any package.

import assert from "node:assert/strict";

/**
 * Asserts the README keeps the repository rule that every README states "Jesus is King" on its second line.
 * @param {string} readme The README text.
 * @returns {void}
 */
export function assertReadmeSecondLineIsJesusIsKing(readme) {
  const lines = readme.split("\n");
  assert.equal(lines[1].trim(), "Jesus is King ✝️");
}
