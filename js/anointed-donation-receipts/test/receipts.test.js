// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import {
  InMemoryReceiptNumbering,
  ReceiptBuilder,
  ReceiptOptions,
  StatementTexts,
} from "../src/index.js";
import { benefit, clock, donor, gift, numbering, organization, receiptOptions } from "./sample.js";

/**
 * Proves a 125.00 cash gift with no benefit becomes the standard receipt: the no-goods-or-services statement, the
 * recommended level, the donor and gift as given, and no quid pro quo split.
 */
test("a small cash gift takes the standard path", () => {
  const receipt = ReceiptBuilder.build(organization(), donor(), gift(), receiptOptions());

  assert.equal(receipt.receiptNumber, "R-000001");
  assert.equal(receipt.issuedOn, "2027-01-15");
  assert.equal(receipt.acknowledgment, "recommended");
  assert.equal(receipt.path, "standard");
  assert.equal(receipt.amountMinor, 12500);
  assert.equal(receipt.nonCashDescription, null);
  assert.equal(receipt.statement, "No goods or services were provided in exchange for this contribution.");
  assert.equal(receipt.quidProQuoResult, null);
  assert.deepEqual(receipt.findings, []);
});

/**
 * Proves a gift of exactly 250.00 is required and its JSON says so, which is the case a $249.99 gift does not hit.
 */
test("a gift at the threshold is required", () => {
  const receipt = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 25000 }), receiptOptions());

  assert.equal(receipt.acknowledgment, "required");
  assert.match(receipt.toJson(), /"acknowledgment": "required"/u);
});

/**
 * Proves a non-cash gift is described by category and text, carries no amount, and its JSON holds no dollar sign.
 */
test("a non-cash receipt is described and never valued", () => {
  const piano = gift({
    kind: "nonCash",
    amountMinor: null,
    description: "A used upright piano",
    nonCashCategory: "property",
  });
  const receipt = ReceiptBuilder.build(organization(), donor(), piano, receiptOptions());

  assert.equal(receipt.path, "nonCash");
  assert.equal(receipt.nonCashDescription, "Property: A used upright piano");
  assert.equal(receipt.amountMinor, null);
  assert.equal(receipt.toJson().includes("$"), false);
});

/**
 * Proves the quid pro quo receipt carries the split and appends the Publication 1771 disclosure to the
 * goods-or-services sentence with one space, so the donor reads one statement.
 */
test("a quid pro quo receipt carries the disclosure", () => {
  const receipt = ReceiptBuilder.build(
    organization(),
    donor(),
    gift({ amountMinor: 10000, benefits: [benefit()] }),
    receiptOptions(),
  );

  assert.equal(receipt.path, "quidProQuo");
  assert.equal(receipt.quidProQuoResult.deductibleMinor, 6000);
  assert.equal(
    receipt.statement,
    "In exchange for this contribution, the organization provided A concert ticket with a good-faith estimated value of $40.00. The amount of the contribution deductible for federal income tax purposes is limited to the excess of $100.00 over the value of goods or services provided, $40.00.",
  );
});

/**
 * Proves the disclosure sentence is left out at or below 75.00 while the split is still computed, so the donor keeps
 * the right deduction without a sentence the IRS does not require.
 */
test("the split stays below 75.00 without the sentence", () => {
  const receipt = ReceiptBuilder.build(
    organization(),
    donor(),
    gift({ amountMinor: 7500, benefits: [benefit()] }),
    receiptOptions(),
  );

  assert.equal(receipt.quidProQuoResult.disclosureRequired, false);
  assert.equal(receipt.quidProQuoResult.deductibleMinor, 3500);
  assert.equal(
    receipt.statement,
    "In exchange for this contribution, the organization provided A concert ticket with a good-faith estimated value of $40.00.",
  );
});

/**
 * Proves a benefit worth more than the payment reaches both the receipt findings and the quid pro quo result, so the
 * reader of either list sees the same warning.
 */
test("a benefit above the payment warns on the receipt", () => {
  const receipt = ReceiptBuilder.build(
    organization(),
    donor(),
    gift({ amountMinor: 10000, benefits: [benefit({ fairMarketValueMinor: 15000 })] }),
    receiptOptions(),
  );

  assert.equal(receipt.findings.length, 1);
  assert.equal(receipt.findings[0].code, "qpq.benefit-exceeds-payment");
  assert.equal(receipt.quidProQuoResult.deductibleMinor, 0);
});

/**
 * Proves a receipt issued after the donor's filing deadline adds the timing Warning, and that the deadline is off by
 * default.
 */
test("a late receipt adds the timing warning", () => {
  const late = ReceiptBuilder.build(
    organization(),
    donor(),
    gift(),
    receiptOptions({ donorFilingDeadline: "2027-01-01" }),
  );
  const onTime = ReceiptBuilder.build(organization(), donor(), gift(), receiptOptions());

  assert.equal(late.findings[0].code, "receipt.timing");
  assert.equal(
    late.findings[0].message,
    "Receipt for gift gift-1 was issued on 2027-01-15, after the donor's likely filing deadline of 2027-01-01.",
  );
  assert.equal(onTime.findings.length, 0);
});

/**
 * Proves an empty statement text is an Error finding on the receipt, never a silent pass that cannot support the
 * deduction.
 */
test("an empty statement is an error finding", () => {
  const texts = new StatementTexts({
    noGoodsOrServices: "   ",
    intangibleReligiousBenefits: "The only goods or services were intangible religious benefits.",
    goodsOrServicesProvided: "The organization provided {description} worth {value}.",
    quidProQuo: "The deduction is limited to the excess of {payment} over {value}.",
  });
  const receipt = ReceiptBuilder.build(organization(), donor(), gift(), receiptOptions({ texts }));

  assert.equal(receipt.findings[0].code, "receipt.missing-statement");
  assert.equal(receipt.findings[0].severity, "error");
});

/**
 * Proves findings are sorted by code, so the same gift always lists them in the same order however they were added.
 */
test("findings are sorted by code", () => {
  const receipt = ReceiptBuilder.build(
    organization(),
    donor(),
    gift({ amountMinor: 10000, benefits: [benefit({ fairMarketValueMinor: 15000 })] }),
    receiptOptions({ donorFilingDeadline: "2027-01-01" }),
  );

  assert.deepEqual(receipt.findings.map((finding) => finding.code), [
    "qpq.benefit-exceeds-payment",
    "receipt.timing",
  ]);
});

/**
 * Proves a gift that belongs to another donor is refused before any receipt is built, and the message names both
 * donors.
 */
test("a gift for another donor throws", () => {
  assert.throws(
    () => ReceiptBuilder.build(organization(), donor({ id: "donor-2" }), gift(), receiptOptions()),
    /Gift gift-1 belongs to donor donor-1, not donor-2\./u,
  );
});

/**
 * Proves a gift in another currency is refused, because the IRS thresholds are US dollar amounts and the library will
 * not convert.
 */
test("a non-USD gift throws", () => {
  assert.throws(
    () => ReceiptBuilder.build(organization(), donor(), gift({ currency: "EUR" }), receiptOptions()),
    /Gift gift-1 currency EUR is not USD; IRS receipt rules apply to USD only\./u,
  );
});

/**
 * Proves one numbering instance hands out a fresh number per receipt, so two receipts cannot share a number.
 */
test("numbering hands out one number per receipt", () => {
  const shared = numbering();
  const options = receiptOptions({ numbering: shared });
  const first = ReceiptBuilder.build(organization(), donor(), gift(), options);
  const second = ReceiptBuilder.build(organization(), donor(), gift(), options);

  assert.equal(first.receiptNumber, "R-000001");
  assert.equal(second.receiptNumber, "R-000002");
});

/**
 * Proves the numbering refuses a missing first number, so a receipt can never start at an assumed zero.
 */
test("numbering needs its first number", () => {
  assert.throws(
    () => new InMemoryReceiptNumbering({ prefix: "R-" }),
    /The first receipt number is required, as an integer; the kit never assumes a start\./u,
  );
});

/**
 * Proves the numbering pads to six digits, so `R-1` never appears next to `R-000002`.
 */
test("numbering pads to six digits", () => {
  const sequence = new InMemoryReceiptNumbering({ prefix: "R-", start: 42 });

  assert.equal(sequence.next(), "R-000042");
});

/**
 * Proves receipt options refuse a missing clock, so no code path can fall back to the machine time.
 */
test("receipt options need a clock", () => {
  assert.throws(
    () => new ReceiptOptions({ texts: StatementTexts.pub1771, numbering: numbering() }),
    /Receipt options need a clock with today\(\)\./u,
  );
  assert.equal(clock().today(), "2027-01-15");
});
