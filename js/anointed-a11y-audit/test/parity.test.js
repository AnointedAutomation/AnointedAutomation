// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import test from "node:test";
import { evaluatePage } from "../src/index.js";

/** Reads one shared fixture. */
function fixture(name) {
  return readFileSync(new URL(`./fixtures/${name}`, import.meta.url), "utf8");
}

/** The rule, status and impact of every finding, in the order the engine reports them. */
function sequence(html) {
  return evaluatePage(html, { pageUrl: "https://example.com/", truncated: false })
    .map((finding) => `${finding.ruleId}|${finding.status === 2 ? "needsReview" : "failed"}|${finding.impact}`);
}

// Proves this stack reports the same rules, statuses and impacts as the .NET test reads from the same expected file.
test("the shared fixtures match the expected sequence", () => {
  const expected = JSON.parse(fixture("expected.json"));

  assert.deepEqual(sequence(fixture("broken.html")), expected.broken);
  assert.deepEqual(sequence(fixture("good.html")), expected.good);
});
