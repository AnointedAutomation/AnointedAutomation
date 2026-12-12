// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import {
  AcknowledgmentLevel,
  AcknowledgmentPolicy,
  InsubstantialPolicy,
  IrsRules,
  QuidProQuo,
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
 * Proves the disclosure starts strictly above 75.00: 74.99 and 75.00 carry the split only, and 75.01 carries the
 * sentence too.
 */
test("quid pro quo disclosure starts above 75.00", () => {
  const low = QuidProQuo.evaluate(gift({ amountMinor: 7499, benefits: [benefit()] }), StatementTexts.pub1771, false);
  const at = QuidProQuo.evaluate(gift({ amountMinor: 7500, benefits: [benefit()] }), StatementTexts.pub1771, false);
  const above = QuidProQuo.evaluate(gift({ amountMinor: 7501, benefits: [benefit()] }), StatementTexts.pub1771, false);

  assert.equal(low.disclosureRequired, false);
  assert.equal(low.statement, null);
  assert.equal(low.deductibleMinor, 3499);
  assert.equal(at.disclosureRequired, false);
  assert.equal(at.deductibleMinor, 3500);
  assert.equal(above.disclosureRequired, true);
  assert.equal(above.deductibleMinor, 3501);
  assert.match(above.statement, /limited to the excess of \$75\.01 over the value of goods or services provided, \$40\.00\./u);
});

/**
 * Proves the deductible part is the payment less the summed benefit value, so two tickets are subtracted together.
 */
test("quid pro quo sums the benefit values", () => {
  const result = QuidProQuo.evaluate(
    gift({ amountMinor: 10000, benefits: [benefit(), benefit({ description: "A second ticket" })] }),
    StatementTexts.pub1771,
    false,
  );

  assert.equal(result.benefitValueMinor, 8000);
  assert.equal(result.deductibleMinor, 2000);
});

/**
 * Proves a benefit worth more than the payment keeps the deduction at zero and adds the one Warning that explains it.
 */
test("a benefit above the payment zeroes the deduction", () => {
  const result = QuidProQuo.evaluate(
    gift({ amountMinor: 10000, benefits: [benefit({ description: "A signed book", fairMarketValueMinor: 15000 })] }),
    StatementTexts.pub1771,
    false,
  );

  assert.equal(result.deductibleMinor, 0);
  assert.equal(result.findings.length, 1);
  assert.equal(result.findings[0].code, "qpq.benefit-exceeds-payment");
  assert.equal(result.findings[0].severity, "warning");
  assert.equal(
    result.findings[0].message,
    "Gift gift-1 benefit value $150.00 exceeds the payment $100.00, so the deductible amount is zero.",
  );
});

/**
 * Proves an insubstantial benefit is neither disclosed nor subtracted, so the whole payment stays deductible.
 */
test("an insubstantial benefit is ignored", () => {
  const result = QuidProQuo.evaluate(
    gift({ amountMinor: 10000, benefits: [benefit({ description: "A bookmark", fairMarketValueMinor: 200, isInsubstantial: true })] }),
    StatementTexts.pub1771,
    false,
  );

  assert.equal(result.disclosureRequired, false);
  assert.equal(result.benefitValueMinor, 0);
  assert.equal(result.deductibleMinor, 10000);
});

/**
 * Proves a benefit that needs a value but has none is an error, never an assumed price.
 */
test("a substantial benefit without a value throws", () => {
  assert.throws(
    () => QuidProQuo.evaluate(
      gift({ amountMinor: 10000, benefits: [benefit({ fairMarketValueMinor: null })] }),
      StatementTexts.pub1771,
      false,
    ),
    /benefit 'A concert ticket' needs fairMarketValueMinor\./u,
  );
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
 * Proves the insubstantial test uses the low-cost article limit whatever the payment is, and the caller's own limits
 * otherwise, so the library never guesses the year's figures.
 */
test("the insubstantial policy uses the caller's limits", () => {
  const policy = new InsubstantialPolicy({
    lowCostArticleMaxMinor: 1500,
    maxBenefitMinor: 12000,
    maxPercentOfPaymentBasisPoints: 2000,
  });

  assert.equal(policy.isInsubstantial(100000, 1500), true);
  assert.equal(policy.isInsubstantial(50000, 10000), true);
  assert.equal(policy.isInsubstantial(50000, 10001), false);
  assert.equal(policy.isInsubstantial(100000, 12001), false);
  assert.throws(() => policy.isInsubstantial(-1, 0), RangeError);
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
