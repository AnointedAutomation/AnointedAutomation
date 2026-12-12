// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import { MoneyFormat, usd } from "../src/index.js";

/**
 * Proves the dollars, cents and grouping commas of a US dollar amount for every row of the .NET theory, so the two
 * stacks print the same text. The name is the .NET twin's, in lower-case words.
 */
test("usd formats", () => {
  const cases = [
    [0, "$0.00"],
    [5, "$0.05"],
    [25000, "$250.00"],
    [123456, "$1,234.56"],
    [100000000, "$1,000,000.00"],
    [-123, "-$1.23"],
  ];

  for (const [minor, expected] of cases) {
    assert.equal(usd(minor), expected, `The text for ${minor} minor units is wrong.`);
  }
});

/**
 * Proves zero minor units print as zero dollars, not as an empty amount.
 */
test("usd formats zero", () => {
  assert.equal(usd(0), "$0.00");
});

/**
 * Proves the grouping comma appears every three digits, so a large receipt matches the .NET text.
 */
test("usd groups thousands", () => {
  assert.equal(usd(123456789), "$1,234,567.89");
});

/**
 * Proves a whole dollar amount keeps its two decimals, because a receipt never prints $250.
 */
test("usd keeps two decimals", () => {
  assert.equal(usd(25000), "$250.00");
});

/**
 * Proves a single cent prints with a leading zero, not as a tenth of a dollar.
 */
test("usd pads the cents", () => {
  assert.equal(usd(1001), "$10.01");
  assert.equal(usd(9), "$0.09");
});

/**
 * Proves a negative amount keeps its sign in front of the currency mark.
 */
test("usd keeps a negative sign", () => {
  assert.equal(usd(-123456), "-$1,234.56");
});

/**
 * Proves money never accepts a fractional number, so no floating point value can reach the text.
 */
test("usd rejects a fractional amount", () => {
  assert.throws(() => usd(12.5), TypeError);
});

/**
 * Proves the exported MoneyFormat object is the same function, so both import styles format identically.
 */
test("MoneyFormat is the same formatter", () => {
  assert.equal(MoneyFormat.usd, usd);
});
