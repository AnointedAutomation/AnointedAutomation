// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import { GENERATED_CASE, caseNames, expected, renderCase, storedFiles } from "./fixture.js";

/**
 * Proves every shared fixture case produces the stored `.NET` bytes: the receipt as JSON, HTML and plain text, and the
 * statement list with each household's HTML and plain text. One changed byte on either side fails here.
 */
test("every fixture case produces the stored bytes", async (t) => {
  for (const caseName of caseNames()) {
    await t.test(caseName, () => {
      const { outputs } = renderCase(caseName);
      assert.ok(outputs.size > 0, `The case ${caseName} produced no output.`);

      for (const [fileName, text] of outputs) {
        assert.equal(text, expected(caseName, fileName), `${caseName}/${fileName} differs from the stored file.`);
        assert.notEqual(text.length, 0, `${caseName}/${fileName} is empty.`);
      }
    });
  }
});

/**
 * Proves a case folder holds exactly the files the harness knows: its input, unless it is generated, and the files
 * this stack produces. A stray file cannot be skipped.
 */
test("every fixture case produces its exact file set", async (t) => {
  for (const caseName of caseNames()) {
    await t.test(caseName, () => {
      const { outputs } = renderCase(caseName);
      const produced = [...outputs.keys()];
      const known = caseName === GENERATED_CASE ? produced : ["input.json", ...produced];

      assert.deepEqual(storedFiles(caseName), [...known].sort());
    });
  }
});

/**
 * Proves the shared cases cover every rule the issue names: the 250.00 threshold on both sides, the 75.00 disclosure
 * on both sides, the insubstantial benefit, the intangible religious benefit, a non-cash gift, the three household
 * grouping rules, the year boundary, the leap day and a non-ASCII name.
 */
test("the fixture cases cover every rule", () => {
  const names = caseNames();

  for (const required of [
    "amount-24999",
    "amount-25000",
    "amount-25001",
    "qpq-7499",
    "qpq-7500",
    "qpq-7501",
    "qpq-100-with-40-ticket",
    "qpq-benefit-exceeds-payment",
    "qpq-insubstantial-only",
    "religious-intangible",
    "noncash-vehicle",
    "household-shared-email",
    "household-address",
    "household-do-not-merge",
    "statement-year-boundary",
    "statement-leap-day",
    "statement-2000-gifts",
    "unicode-names",
  ]) {
    assert.ok(names.includes(required), `The shared fixtures no longer hold ${required}.`);
  }
});

/**
 * Proves the 2,000 gift year stays in sequence: 2,000 numbered lines, the last one R-002000, and the stored cash total
 * of 4,001,000 minor units.
 */
test("the two thousand gift year keeps its scale", () => {
  const { outputs } = renderCase(GENERATED_CASE);
  const statements = JSON.parse(outputs.get("statements.json"));

  assert.equal(statements.length, 1);
  assert.equal(statements[0].lines.length, 2000);
  assert.equal(statements[0].lines[0].receiptNumber, "R-000001");
  assert.equal(statements[0].lines[1999].receiptNumber, "R-002000");
  assert.equal(statements[0].cashTotalMinor, 4001000);
});

/**
 * Proves the receipt HTML of one case carries the escaped name and the plain text carries the real one, so the two
 * renderings of one receipt stay in step.
 */
test("one case renders the same name in html and text", () => {
  const { outputs } = renderCase("unicode-names");

  assert.match(outputs.get("receipt.html"), /Jos&#233; &#209;&#250;&#241;ez 李雷/u);
  assert.match(outputs.get("receipt.txt"), /Donor: José Ñúñez 李雷/u);
});
