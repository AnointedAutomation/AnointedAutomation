// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import {
  AcknowledgmentLevel,
  InMemoryReceiptNumbering,
  ReceiptBuilder,
  ReceiptOptions,
  ReceiptPath,
  StatementTexts,
} from "../src/index.js";
import { benefit, clock, donor, gift, numbering, organization, receiptOptions } from "./sample.js";

// Covers #827 and #829: one gift becomes one receipt with the acknowledgment level, the exact goods-or-services
// statement, the rule path and the typed findings, and a non-cash acknowledgment describes the property without ever
// valuing it. Each test carries the name of its .NET twin in ReceiptBuilderTests or NonCashReceiptTests, in lower-case
// words, with the same assertion.

const NO_GOODS = "No goods or services were provided in exchange for this contribution.";

const GOODS_TICKET =
  "In exchange for this contribution, the organization provided A concert ticket with a good-faith estimated value of $40.00.";

const DISCLOSURE_TICKET =
  "The amount of the contribution deductible for federal income tax purposes is limited to the excess of $100.00 over the value of goods or services provided, $40.00.";

/**
 * Receipt options with a fixed issue date and an optional filing deadline.
 *
 * @param {string} issuedOn The date the clock answers.
 * @param {string|null} deadline The donor's filing deadline, or null.
 * @returns {ReceiptOptions} The options.
 */
function options(issuedOn = "2027-01-15", deadline = null) {
  return receiptOptions({ clock: clock(issuedOn), donorFilingDeadline: deadline });
}

/**
 * A non-cash gift of the sample donor, with no amount.
 *
 * @param {string} description The property text.
 * @param {string} category The non-cash category.
 * @param {object[]} benefits The benefits that came with the gift.
 * @returns {import("../src/models.js").Gift} The gift.
 */
function nonCash(description, category, benefits = []) {
  return gift({ kind: "nonCash", amountMinor: null, description, nonCashCategory: category, benefits });
}

/**
 * Proves a 249.99 gift is recommended and still carries the exact no goods or services statement on the standard path.
 */
test("build 24999 is recommended", () => {
  const receipt = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 24999 }), options());

  assert.equal(receipt.acknowledgment, AcknowledgmentLevel.Recommended);
  assert.equal(receipt.statement, NO_GOODS);
  assert.equal(receipt.statement, StatementTexts.pub1771.noGoodsOrServices);
  assert.equal(receipt.path, ReceiptPath.Standard);
});

/**
 * Proves a gift of exactly 250.00 is required, because the IRS threshold is "250 or more".
 */
test("build 25000 is required", () => {
  const receipt = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 25000 }), options());

  assert.equal(receipt.acknowledgment, AcknowledgmentLevel.Required);
  assert.equal(receipt.statement, StatementTexts.pub1771.noGoodsOrServices);
});

/**
 * Proves anything above 250.00 is required too, so the boundary is not an off-by-one.
 */
test("build 25001 is required", () => {
  const receipt = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 25001 }), options());

  assert.equal(receipt.acknowledgment, AcknowledgmentLevel.Required);
});

/**
 * Proves a non-cash gift is always required, has no amount, and carries its description instead of a value.
 */
test("build non cash is required and no amount", () => {
  const receipt = ReceiptBuilder.build(organization(), donor(), nonCash("A used piano", "property"), options());

  assert.equal(receipt.acknowledgment, AcknowledgmentLevel.Required);
  assert.equal(receipt.amountMinor, null);
  assert.equal(receipt.nonCashDescription, "Property: A used piano");
  assert.equal(receipt.path, ReceiptPath.NonCash);
  assert.equal(receipt.statement, StatementTexts.pub1771.noGoodsOrServices);
});

/**
 * Proves a non-cash gift that also came with a 50.00 dinner states the goods and services instead of falsely claiming
 * none were provided.
 */
test("build non cash with benefit uses goods or services statement", () => {
  const receipt = ReceiptBuilder.build(
    organization(),
    donor(),
    nonCash("A used piano", "property", [benefit({ description: "A dinner", fairMarketValueMinor: 5000 })]),
    options(),
  );

  assert.equal(receipt.path, ReceiptPath.NonCash);
  assert.equal(receipt.nonCashDescription, "Property: A used piano");
  assert.equal(
    receipt.statement,
    "In exchange for this contribution, the organization provided A dinner with a good-faith estimated value of $50.00.",
  );
  assert.notEqual(receipt.statement, StatementTexts.pub1771.noGoodsOrServices);
});

/**
 * Proves a 100.00 gift with a 40.00 concert ticket is routed to the quid pro quo path and carries the computed split,
 * so the receipt and the rule agree.
 */
test("build ticket benefit routes to quid pro quo", () => {
  const receipt = ReceiptBuilder.build(
    organization(),
    donor(),
    gift({ amountMinor: 10000, benefits: [benefit()] }),
    options(),
  );

  assert.equal(receipt.path, ReceiptPath.QuidProQuo);
  assert.notEqual(receipt.quidProQuoResult, null);
  assert.equal(receipt.quidProQuoResult.deductibleMinor, 6000);
  assert.ok(receipt.statement.includes(GOODS_TICKET));
});

/**
 * Proves the receipt statement of a disclosed quid pro quo gift holds the goods-or-services sentence and then the
 * Publication 1771 disclosure, so the donor reads the split without a second document.
 */
test("build quid pro quo statement has both sentences", () => {
  const receipt = ReceiptBuilder.build(
    organization(),
    donor(),
    gift({ amountMinor: 10000, benefits: [benefit()] }),
    options(),
  );

  assert.equal(receipt.statement, `${GOODS_TICKET} ${DISCLOSURE_TICKET}`);
  assert.equal(receipt.path, ReceiptPath.QuidProQuo);
});

/**
 * Proves a religious organization with only intangible religious benefits gets the Publication 1771 statement.
 */
test("build religious intangible only uses religious statement", () => {
  const receipt = ReceiptBuilder.build(
    organization({ isReligiousOrg: true }),
    donor(),
    gift({
      amountMinor: 30000,
      benefits: [benefit({ description: "A religious ceremony", fairMarketValueMinor: null, isIntangibleReligious: true })],
    }),
    options(),
  );

  assert.equal(receipt.path, ReceiptPath.Standard);
  assert.equal(receipt.statement, StatementTexts.pub1771.intangibleReligiousBenefits);
});

/**
 * Proves the same intangible religious benefit is ordinary goods or services at a non-religious organization.
 */
test("build non religious intangible does not use religious statement", () => {
  const receipt = ReceiptBuilder.build(
    organization(),
    donor(),
    gift({
      amountMinor: 30000,
      benefits: [benefit({ description: "A religious ceremony", fairMarketValueMinor: 4000, isIntangibleReligious: true })],
    }),
    options(),
  );

  assert.equal(receipt.path, ReceiptPath.QuidProQuo);
  assert.notEqual(receipt.statement, StatementTexts.pub1771.intangibleReligiousBenefits);
  assert.ok(receipt.statement.startsWith(
    "In exchange for this contribution, the organization provided A religious ceremony with a good-faith estimated value of $40.00.",
  ));
  assert.notEqual(receipt.quidProQuoResult, null);
  assert.equal(receipt.quidProQuoResult.disclosureRequired, true);
});

/**
 * Proves a euro gift is rejected with the exact message, because the IRS thresholds are US dollars.
 */
test("build euro gift throws", () => {
  assert.throws(
    () => ReceiptBuilder.build(organization(), donor(), gift({ currency: "EUR" }), options()),
    {
      name: "TypeError",
      message: "Gift gift-1 currency EUR is not USD; IRS receipt rules apply to USD only.",
    },
  );
});

/**
 * Proves a benefit that needs a value but has none fails fast, naming the gift and the benefit.
 */
test("build missing benefit value throws", () => {
  assert.throws(
    () => ReceiptBuilder.build(
      organization(),
      donor(),
      gift({ amountMinor: 10000, benefits: [benefit({ fairMarketValueMinor: null })] }),
      options(),
    ),
    {
      name: "TypeError",
      message: "Gift gift-1 benefit 'A concert ticket' needs fairMarketValueMinor.",
    },
  );
});

/**
 * Proves an issue date after the donor's filing deadline adds one timing warning that names the gift.
 */
test("build after filing deadline adds timing warning", () => {
  const receipt = ReceiptBuilder.build(
    organization(),
    donor(),
    gift({ amountMinor: 30000 }),
    options("2027-05-01", "2027-04-15"),
  );

  assert.equal(receipt.findings.length, 1);
  assert.equal(receipt.findings[0].code, "receipt.timing");
  assert.equal(receipt.findings[0].severity, "warning");
  assert.equal(receipt.findings[0].subjectId, "gift-1");
});

/**
 * Proves the timing rule is off when the caller gives no filing deadline, which is the default.
 */
test("build no deadline no timing finding", () => {
  const receipt = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 30000 }), options("2027-05-01"));

  assert.deepEqual([...receipt.findings], []);
});

/**
 * Proves two builds with the same fixed clock and numbering produce byte-identical JSON.
 */
test("build same inputs to json is byte identical", () => {
  const target = gift({ amountMinor: 30000, benefits: [benefit()] });

  const first = ReceiptBuilder.build(organization(), donor(), target, options());
  const second = ReceiptBuilder.build(organization(), donor(), target, options());

  assert.equal(first.toJson(), second.toJson());
  assert.deepEqual([...Buffer.from(first.toJson(), "utf8")], [...Buffer.from(second.toJson(), "utf8")]);
});

/**
 * Proves the JSON names, enum casing, dates and indentation are the agreed wire form.
 */
test("build to json uses camel case and strings", () => {
  const receipt = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 30000 }), options());
  const json = receipt.toJson();

  assert.ok(json.includes('"receiptNumber": "R-000001"'));
  assert.ok(json.includes('"issuedOn": "2027-01-15"'));
  assert.ok(json.includes('"giftDate": "2026-12-01"'));
  assert.ok(json.includes('"acknowledgment": "required"'));
  assert.ok(json.includes('"path": "standard"'));
  assert.ok(json.includes('"quidProQuoResult": null'));
  assert.ok(json.includes('"findings": []'));
});

/**
 * Proves the receipt carries the organization, donor and gift identity and the issue date.
 */
test("build fills receipt fields", () => {
  const receipt = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 12500 }), options());

  assert.equal(receipt.receiptNumber, "R-000001");
  assert.equal(receipt.issuedOn, "2027-01-15");
  assert.equal(receipt.organizationName, "Example Charity");
  assert.equal(receipt.organizationEin, "12-3456789");
  assert.equal(receipt.donorId, "donor-1");
  assert.equal(receipt.donorName, "Example Donor");
  assert.equal(receipt.giftId, "gift-1");
  assert.equal(receipt.giftDate, "2026-12-01");
  assert.equal(receipt.amountMinor, 12500);
  assert.equal(receipt.nonCashDescription, null);
  assert.equal(receipt.acknowledgment, AcknowledgmentLevel.Recommended);
  assert.deepEqual([...receipt.findings], []);
});

/**
 * Proves the numbering advances once per receipt and stays under the caller's prefix.
 */
test("build numbering advances", () => {
  const shared = options();
  const cash = gift({ amountMinor: 12500 });

  const first = ReceiptBuilder.build(organization(), donor(), cash, shared).receiptNumber;
  const second = ReceiptBuilder.build(organization(), donor(), cash, shared).receiptNumber;

  assert.equal(first, "R-000001");
  assert.equal(second, "R-000002");
});

/**
 * Proves a gift acknowledged to the wrong donor is an error, not a receipt that credits the wrong person.
 */
test("build wrong donor throws", () => {
  assert.throws(
    () => ReceiptBuilder.build(organization(), donor({ id: "donor-2" }), gift({ amountMinor: 10000 }), options()),
    {
      name: "TypeError",
      message: "Gift gift-1 belongs to donor donor-1, not donor-2.",
    },
  );
});

/**
 * Proves an empty statement text is an error finding, sorted with the timing warning by code.
 */
test("build empty statement adds missing statement error", () => {
  const texts = new StatementTexts({
    noGoodsOrServices: " ",
    intangibleReligiousBenefits: StatementTexts.pub1771.intangibleReligiousBenefits,
    goodsOrServicesProvided: StatementTexts.pub1771.goodsOrServicesProvided,
    quidProQuo: StatementTexts.pub1771.quidProQuo,
  });
  const receipt = ReceiptBuilder.build(
    organization(),
    donor(),
    gift({ amountMinor: 30000 }),
    receiptOptions({ texts, clock: clock("2027-05-01"), donorFilingDeadline: "2027-04-15" }),
  );

  assert.equal(receipt.findings.length, 2);
  assert.equal(receipt.findings[0].code, "receipt.missing-statement");
  assert.equal(receipt.findings[0].severity, "error");
  assert.equal(receipt.findings[1].code, "receipt.timing");
});

/**
 * Proves several reportable benefits are described in order and their values are summed once.
 */
test("build multiple benefits join descriptions and sum values", () => {
  const receipt = ReceiptBuilder.build(
    organization(),
    donor(),
    gift({
      amountMinor: 10000,
      benefits: [
        benefit({ description: "A dinner", fairMarketValueMinor: 2500 }),
        benefit({ description: "A book", fairMarketValueMinor: 1500 }),
      ],
    }),
    options(),
  );

  assert.ok(receipt.statement.startsWith(
    "In exchange for this contribution, the organization provided A dinner, A book with a good-faith estimated value of $40.00.",
  ));
  assert.notEqual(receipt.quidProQuoResult, null);
  assert.equal(receipt.quidProQuoResult.deductibleMinor, 6000);
});

/**
 * Proves an insubstantial benefit does not route the gift to quid pro quo or into the statement.
 */
test("build insubstantial benefit stays standard", () => {
  const receipt = ReceiptBuilder.build(
    organization(),
    donor(),
    gift({ amountMinor: 10000, benefits: [benefit({ description: "A bookmark", fairMarketValueMinor: 200, isInsubstantial: true })] }),
    options(),
  );

  assert.equal(receipt.path, ReceiptPath.Standard);
  assert.equal(receipt.statement, StatementTexts.pub1771.noGoodsOrServices);
});

/**
 * Proves every required argument is checked, so no receipt is built from a null.
 */
test("build null arguments throw", () => {
  const target = gift({ amountMinor: 10000 });
  const valid = options();

  assert.throws(() => ReceiptBuilder.build(null, donor(), target, valid), TypeError);
  assert.throws(() => ReceiptBuilder.build(organization(), null, target, valid), TypeError);
  assert.throws(() => ReceiptBuilder.build(organization(), donor(), null, valid), TypeError);
  assert.throws(() => ReceiptBuilder.build(organization(), donor(), target, null), TypeError);
});

/**
 * Proves a non-cash receipt carries "Vehicle: 2012 sedan", no amount and no dollar sign anywhere in its JSON, so the
 * acknowledgment describes the property without valuing it (IRS Publication 526).
 */
test("build non cash has description no dollar", () => {
  const receipt = ReceiptBuilder.build(organization(), donor(), nonCash("2012 sedan", "vehicle"), options());

  assert.equal(receipt.nonCashDescription, "Vehicle: 2012 sedan");
  assert.equal(receipt.amountMinor, null);
  const json = receipt.toJson();
  assert.ok(json.includes("Vehicle: 2012 sedan"));
  assert.equal(json.includes("$"), false);
});

/**
 * Proves the description names the category and the free text, so the printed line says what kind of property was
 * given, and the receipt keeps the gift identity without a value.
 */
test("build non cash description names category and text", () => {
  const target = nonCash("100 shares of an index fund", "securities");
  const receipt = ReceiptBuilder.build(organization(), donor(), target, options());

  assert.equal(receipt.nonCashDescription, "Securities: 100 shares of an index fund");
  assert.equal(receipt.giftId, target.id);
  assert.equal(receipt.donorId, target.donorId);
  assert.equal(receipt.amountMinor, null);
  assert.equal(receipt.statement, StatementTexts.pub1771.noGoodsOrServices);
  assert.equal(receipt.toJson().includes("$"), false);
});

/**
 * Proves a cash-type receipt still carries its amount and prints no non-cash description, so the non-cash path does not
 * leak into the ordinary one.
 */
test("build cash gets amount and no non cash description", () => {
  const receipt = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 12500 }), options());

  assert.equal(receipt.amountMinor, 12500);
  assert.equal(receipt.nonCashDescription, null);
});

/**
 * Proves a gift acknowledged to a different donor is an error instead of a receipt that credits the wrong person.
 */
test("build gift of another donor throws", () => {
  assert.throws(
    () => ReceiptBuilder.build(organization(), donor({ id: "donor-2" }), gift({ amountMinor: 12500 }), options()),
    {
      name: "TypeError",
      message: "Gift gift-1 belongs to donor donor-1, not donor-2.",
    },
  );
});

/**
 * Proves the numbering starts at the caller's number and advances by one on every call.
 */
test("next starts at given number and advances", () => {
  const sequence = numbering();

  assert.equal(sequence.next(), "R-000001");
  assert.equal(sequence.next(), "R-000002");
});

/**
 * Proves one numbering under many callers at once hands out every number exactly once, in order, with no gap and no
 * repeat, so two receipts can never share a number however the calls are scheduled.
 */
test("next is thread safe", async () => {
  const sequence = numbering();
  const callers = 500;

  const taken = await Promise.all(
    Array.from({ length: callers }, () => Promise.resolve().then(() => sequence.next())),
  );

  assert.equal(new Set(taken).size, callers);
  assert.deepEqual(taken, Array.from({ length: callers }, (_, index) => `R-${String(index + 1).padStart(6, "0")}`));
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

/**
 * Proves the disclosure sentence is left out at or below 75.00 while the split is still computed, so the donor keeps
 * the right deduction without a sentence the IRS does not require.
 */
test("the split stays below 75.00 without the sentence", () => {
  const receipt = ReceiptBuilder.build(
    organization(),
    donor(),
    gift({ amountMinor: 7500, benefits: [benefit()] }),
    options(),
  );

  assert.equal(receipt.quidProQuoResult.disclosureRequired, false);
  assert.equal(receipt.quidProQuoResult.deductibleMinor, 3500);
  assert.equal(receipt.statement, GOODS_TICKET);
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
    options(),
  );

  assert.equal(receipt.findings.length, 1);
  assert.equal(receipt.findings[0].code, "qpq.benefit-exceeds-payment");
  assert.equal(receipt.quidProQuoResult.deductibleMinor, 0);
});

/**
 * Proves findings are sorted by code, so the same gift always lists them in the same order however they were added.
 */
test("findings are sorted by code", () => {
  const receipt = ReceiptBuilder.build(
    organization(),
    donor(),
    gift({ amountMinor: 10000, benefits: [benefit({ fairMarketValueMinor: 15000 })] }),
    options("2027-01-15", "2027-01-01"),
  );

  assert.deepEqual(receipt.findings.map((finding) => finding.code), [
    "qpq.benefit-exceeds-payment",
    "receipt.timing",
  ]);
});
