// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import {
  AcknowledgmentLevel,
  AcknowledgmentPolicy,
  InsubstantialPolicy,
  IrsRules,
  ReceiptPath,
  StatementTexts,
  evaluateReceiptRules,
} from "../src/index.js";
import { benefit, gift, organization } from "./sample.js";

/**
 * Proves the two IRS thresholds are the published dollar amounts in minor units, in the one place they live.
 */
test("irs thresholds are the published amounts", () => {
  assert.equal(IrsRules.acknowledgmentThresholdMinor, 25000);
  assert.equal(IrsRules.quidProQuoThresholdMinor, 7500);
});

/**
 * Proves 249.99 is recommended, exactly 250.00 is required and 250.01 is required, so the threshold includes its own
 * amount and a one-cent rounding cannot slip under it.
 */
test("acknowledgment level changes at 250.00", () => {
  assert.equal(AcknowledgmentPolicy.for(gift({ amountMinor: 24999 })), AcknowledgmentLevel.Recommended);
  assert.equal(AcknowledgmentPolicy.for(gift({ amountMinor: 25000 })), AcknowledgmentLevel.Required);
  assert.equal(AcknowledgmentPolicy.for(gift({ amountMinor: 25001 })), AcknowledgmentLevel.Required);
});

/**
 * Proves every non-cash gift is required, because the charity does not know how the donor will value the property.
 */
test("a non-cash gift is always required", () => {
  const piano = gift({
    kind: "nonCash",
    amountMinor: null,
    description: "A used upright piano",
    nonCashCategory: "property",
  });

  assert.equal(AcknowledgmentPolicy.for(piano), AcknowledgmentLevel.Required);
});

/**
 * Proves a cash gift with no benefit takes the standard path and the exact no-goods-or-services statement.
 */
test("the standard path states no goods or services", () => {
  const rules = evaluateReceiptRules(organization(), gift({ amountMinor: 25000 }), StatementTexts.pub1771);

  assert.equal(rules.path, ReceiptPath.Standard);
  assert.equal(rules.statement, "No goods or services were provided in exchange for this contribution.");
});

/**
 * Proves the goods-or-services statement names each benefit and their summed value, including on a non-cash gift.
 */
test("the goods-or-services statement names every benefit", () => {
  const rules = evaluateReceiptRules(
    organization(),
    gift({ amountMinor: 10000, benefits: [benefit(), benefit({ description: "A program", fairMarketValueMinor: 2000 })] }),
    StatementTexts.pub1771,
  );

  assert.equal(rules.path, ReceiptPath.QuidProQuo);
  assert.equal(
    rules.statement,
    "In exchange for this contribution, the organization provided A concert ticket, A program with a good-faith estimated value of $60.00.",
  );
});

/**
 * Proves an intangible religious benefit is not goods or services at a religious organization, so the receipt takes
 * the standard path and the Publication 1771 intangible-religious-benefits statement.
 */
test("a religious organization states intangible religious benefits", () => {
  const church = organization({ isReligiousOrg: true });
  const giftWithCeremony = gift({
    amountMinor: 30000,
    benefits: [benefit({ description: "A religious ceremony", fairMarketValueMinor: null, isIntangibleReligious: true })],
  });

  const rules = evaluateReceiptRules(church, giftWithCeremony, StatementTexts.pub1771);

  assert.equal(rules.path, ReceiptPath.Standard);
  assert.equal(
    rules.statement,
    "The only goods or services provided in exchange for this contribution were intangible religious benefits.",
  );
});

/**
 * Proves the same intangible religious benefit is ordinary goods or services at a non-religious organization, which
 * must name it and give its value.
 */
test("a non-religious organization treats it as goods or services", () => {
  const rules = evaluateReceiptRules(
    organization(),
    gift({
      amountMinor: 30000,
      benefits: [benefit({ description: "A religious ceremony", fairMarketValueMinor: 5000, isIntangibleReligious: true })],
    }),
    StatementTexts.pub1771,
  );

  assert.equal(rules.path, ReceiptPath.QuidProQuo);
  assert.equal(
    rules.statement,
    "In exchange for this contribution, the organization provided A religious ceremony with a good-faith estimated value of $50.00.",
  );
});

/**
 * Proves a non-cash gift is described as "Category: text" with the category name the .NET enum prints, and carries no
 * value at all.
 */
test("a non-cash gift is described and never valued", () => {
  const rules = evaluateReceiptRules(
    organization(),
    gift({ kind: "nonCash", amountMinor: null, description: "2012 sedan", nonCashCategory: "vehicle" }),
    StatementTexts.pub1771,
  );

  assert.equal(rules.path, ReceiptPath.NonCash);
  assert.equal(rules.nonCashDescription, "Vehicle: 2012 sedan");
});

/**
 * Proves an unknown non-cash category fails fast instead of printing a raw value next to the property description.
 */
test("an unknown non-cash category throws", () => {
  const unknown = gift({
    kind: "nonCash",
    amountMinor: null,
    description: "A thing",
    nonCashCategory: "gadget",
  });

  assert.throws(
    () => evaluateReceiptRules(organization(), unknown, StatementTexts.pub1771),
    /Gift gift-1 non-cash category gadget is not a NonCashCategory value\./u,
  );
});

/**
 * Proves the three paths of the test: a low-cost article passes whatever the payment is, a benefit inside both the cap
 * and the share of the payment passes, and a benefit over either limit fails. The name is the .NET twin's, in
 * lower-case words.
 */
test("is insubstantial cases", () => {
  const policy = new InsubstantialPolicy({
    lowCostArticleMaxMinor: 2500,
    maxBenefitMinor: 4000,
    maxPercentOfPaymentBasisPoints: 2000,
  });
  const cases = [
    [1000000, 2500, true],
    [10000, 2501, false],
    [10000, 2000, true],
    [20000, 3999, true],
    [100000, 4000, true],
    [100000, 4001, false],
  ];

  for (const [paymentMinor, benefitValueMinor, expected] of cases) {
    assert.equal(
      policy.isInsubstantial(paymentMinor, benefitValueMinor),
      expected,
      `The policy answered wrongly for a ${paymentMinor} payment and a ${benefitValueMinor} benefit.`,
    );
  }
});

/**
 * Proves the share of the payment is exactly a percentage: 20 percent of 100.00 is 20.00, not more.
 */
test("is insubstantial uses integer percent of payment", () => {
  const policy = new InsubstantialPolicy({
    lowCostArticleMaxMinor: 0,
    maxBenefitMinor: 10000,
    maxPercentOfPaymentBasisPoints: 2000,
  });

  assert.equal(policy.isInsubstantial(10000, 2000), true);
  assert.equal(policy.isInsubstantial(10000, 2001), false);
  assert.equal(policy.isInsubstantial(999, 199), true);
  assert.equal(policy.isInsubstantial(999, 200), false);
});

/**
 * Proves the limits are kept as the caller passed them, so no default hides a legal amount.
 */
test("constructor keeps the caller limits", () => {
  const policy = new InsubstantialPolicy({
    lowCostArticleMaxMinor: 2500,
    maxBenefitMinor: 12500,
    maxPercentOfPaymentBasisPoints: 2000,
  });

  assert.equal(policy.lowCostArticleMaxMinor, 2500);
  assert.equal(policy.maxBenefitMinor, 12500);
  assert.equal(policy.maxPercentOfPaymentBasisPoints, 2000);
});

/**
 * Proves a negative limit or a share outside 0 to 10000 is an error, not a silent zero.
 */
test("constructor rejects impossible limits", () => {
  assert.throws(
    () => new InsubstantialPolicy({ lowCostArticleMaxMinor: -1, maxBenefitMinor: 4000, maxPercentOfPaymentBasisPoints: 2000 }),
    RangeError,
  );
  assert.throws(
    () => new InsubstantialPolicy({ lowCostArticleMaxMinor: 2500, maxBenefitMinor: -1, maxPercentOfPaymentBasisPoints: 2000 }),
    RangeError,
  );
  assert.throws(
    () => new InsubstantialPolicy({ lowCostArticleMaxMinor: 2500, maxBenefitMinor: 4000, maxPercentOfPaymentBasisPoints: -1 }),
    RangeError,
  );
  assert.throws(
    () => new InsubstantialPolicy({ lowCostArticleMaxMinor: 2500, maxBenefitMinor: 4000, maxPercentOfPaymentBasisPoints: 10001 }),
    RangeError,
  );
});

/**
 * Proves a negative amount is rejected, so money never moves backwards through the rule.
 */
test("is insubstantial rejects negative amounts", () => {
  const policy = new InsubstantialPolicy({
    lowCostArticleMaxMinor: 2500,
    maxBenefitMinor: 4000,
    maxPercentOfPaymentBasisPoints: 2000,
  });

  assert.throws(() => policy.isInsubstantial(-1, 1000), RangeError);
  assert.throws(() => policy.isInsubstantial(10000, -1), RangeError);
});

/**
 * Proves a statement text that is missing is refused, so a receipt cannot silently lose a sentence.
 */
test("statement texts refuse a missing text", () => {
  assert.throws(
    () => new StatementTexts({ noGoodsOrServices: "a", intangibleReligiousBenefits: "b", goodsOrServicesProvided: "c" }),
    /StatementTexts quidProQuo is required\./u,
  );
});
