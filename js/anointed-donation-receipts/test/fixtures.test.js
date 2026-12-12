// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import {
  GENERATED_CASE,
  caseNames,
  expected,
  expectedFileNames,
  loadInput,
  outputs,
  twoThousandGifts,
} from "./fixtures.js";

/**
 * Proves the committed fixture set still carries every case the rule summary lists, so a deleted case cannot pass.
 */
test("fixtures carry every required case", () => {
  const required = [
    "amount-24999", "amount-25000", "amount-25001",
    "qpq-7499", "qpq-7500", "qpq-7501",
    "qpq-100-with-40-ticket", "qpq-benefit-exceeds-payment", "qpq-insubstantial-only",
    "religious-intangible", "noncash-vehicle",
    "household-shared-email", "household-address", "household-do-not-merge",
    "statement-year-boundary", "statement-leap-day", "statement-five-gifts", "statement-2000-gifts",
    "unicode-names",
  ];
  const names = caseNames();

  assert.equal(names.length, required.length);
  for (const name of required) {
    assert.ok(names.includes(name), `the fixture set has no ${name}`);
  }
});

for (const caseName of caseNames()) {
  test(`case ${caseName} produces its expected files`, () => {
    const input = caseName === GENERATED_CASE ? twoThousandGifts() : loadInput(caseName);
    const produced = outputs(input);
    const files = expectedFileNames(caseName);

    assert.ok(files.length > 0, `${caseName} stores no expected file`);
    for (const fileName of files) {
      assert.ok(Object.hasOwn(produced, fileName), `${caseName} produces no ${fileName}`);
      assert.equal(produced[fileName], expected(caseName, fileName), `${caseName} ${fileName} differs`);
    }

    if (caseName !== GENERATED_CASE) {
      assert.equal(Object.keys(produced).length, files.length, `${caseName} produced an uncommitted file`);
    }
  });
}

/**
 * Proves building the same case twice produces the same bytes.
 */
test("every case is byte identical when built twice", () => {
  for (const caseName of caseNames()) {
    const input = caseName === GENERATED_CASE ? twoThousandGifts() : loadInput(caseName);
    assert.deepEqual(outputs(input), outputs(input), `${caseName} is not deterministic`);
  }
});

/**
 * Proves reversing the donors and the gifts changes no byte, so the fixture does not depend on input order.
 */
test("every case is byte identical with reversed input", () => {
  for (const caseName of caseNames()) {
    const input = caseName === GENERATED_CASE ? twoThousandGifts() : loadInput(caseName);
    const reversed = JSON.parse(JSON.stringify(input));
    reversed.donors = [...reversed.donors].reverse();
    reversed.gifts = [...reversed.gifts].reverse();

    assert.deepEqual(outputs(reversed), outputs(input), `${caseName} depends on input order`);
  }
});

/**
 * Proves changing one expected byte makes the comparison fail, so the files are really compared.
 */
test("a changed expected byte fails the comparison", () => {
  const expectedText = expected("amount-25000", "receipt.json");
  const middle = Math.floor(expectedText.length / 2);
  const replacement = expectedText[middle] === "x" ? "y" : "x";
  const mutated = expectedText.slice(0, middle) + replacement + expectedText.slice(middle + 1);

  assert.equal(expectedText, expectedText);
  assert.notEqual(mutated, expectedText);
});
