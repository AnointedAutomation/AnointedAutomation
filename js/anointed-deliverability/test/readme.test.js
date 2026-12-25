// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import { existsSync, readFileSync } from "node:fs";
import { resolve } from "node:path";
import test from "node:test";
import { fileURLToPath } from "node:url";
import { assertReadmeSecondLineIsJesusIsKing } from "../../scripts/readmeAssertions.mjs";

const packageRoot = fileURLToPath(new URL("..", import.meta.url));
const readme = readFileSync(new URL("../README.md", import.meta.url), "utf8");

// Proves the README keeps the repository rule that every README states "Jesus is King" on its second line, so the
// package page carries the same witness as every other kit in AnointedAutomation.
test("readme_secondLine_isJesusIsKing", () => {
  assertReadmeSecondLineIsJesusIsKing(readme);
});

// Proves every relative link in the README points at a file that exists, so a reader never follows a dead link; the
// absolute GitHub links are left alone because they resolve outside this checkout.
test("readme_relativeLinks_resolve", () => {
  const links = [...readme.matchAll(/\]\((?!https?:|mailto:|#)([^)\s#]+)(?:#[^)]*)?\)/g)].map((match) => match[1]);

  assert.ok(links.length > 0, "the README must link to a file in the repository");
  for (const link of links) {
    const target = resolve(packageRoot, link);
    assert.ok(existsSync(target), `the README links to a missing file: ${link}`);
  }
});
