// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import test from "node:test";
import { assertReadmeSecondLineIsJesusIsKing } from "../../scripts/readmeAssertions.mjs";

const readme = readFileSync(new URL("../README.md", import.meta.url), "utf8");

/**
 * Proves the README keeps the repository rule that every README states "Jesus is King" on its second line, so the
 * package page carries the same witness as every other kit in AnointedAutomation.
 */
test("readme_secondLine_isJesusIsKing", () => {
  assertReadmeSecondLineIsJesusIsKing(readme);
});

/**
 * Proves the README links only to absolute URLs or in-page anchors. A relative link points outside the package folder,
 * so it breaks on the page a reader sees after an install, and the rule in the repository is that a README links to the
 * GitHub URL instead.
 */
test("readme_hasNoRelativeLinks", () => {
  const relative = [...readme.matchAll(/\]\((?!https?:\/\/|#)/g)].map((match) => readme.slice(match.index, match.index + 60));

  assert.deepEqual(relative, [], "the README has a link that is not an absolute URL or an anchor");
});
