// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import { QuidProQuo, StatementTexts } from "../src/index.js";
import { benefit, gift } from "./sample.js";

// Covers #828: the quid pro quo disclosure over 75.00 and the deductible split, in integer minor units, with the
// boundary at exactly 75.00 and the one warning the rule can raise. Every test carries the name of its .NET twin in
// QuidProQuoTests, in lower-case words, with the same assertion.

/**
 * Proves the Publication 1771 example holds: a 100.00 payment with a 40.00 ticket is disclosed, 60.00 is deductible,
 * and the disclosure names both amounts.
 */
test("evaluate 100 with 40 ticket discloses and 60 deductible", () => {
  const result = QuidProQuo.evaluate(gift({ amountMinor: 10000, benefits: [benefit()] }), StatementTexts.pub1771, false);

  assert.equal(result.disclosureRequired, true);
  assert.equal(result.paymentMinor, 10000);
  assert.equal(result.benefitValueMinor, 4000);
  assert.equal(result.deductibleMinor, 6000);
  assert.notEqual(result.statement, null);
  assert.ok(result.statement.includes("$100.00"));
  assert.ok(result.statement.includes("$40.00"));
  assert.deepEqual([...result.findings], []);
});

/**
 * Proves a payment of exactly 75.00 is not over the threshold, so no disclosure is required and the split is still
 * computed.
 */
test("evaluate 7500 not required", () => {
  const result = QuidProQuo.evaluate(gift({ amountMinor: 7500, benefits: [benefit()] }), StatementTexts.pub1771, false);

  assert.equal(result.disclosureRequired, false);
  assert.equal(result.statement, null);
  assert.equal(result.deductibleMinor, 3500);
});

/**
 * Proves one cent over the threshold needs the disclosure, so the boundary is not an off-by-one.
 */
test("evaluate 7501 required", () => {
  const result = QuidProQuo.evaluate(gift({ amountMinor: 7501, benefits: [benefit()] }), StatementTexts.pub1771, false);

  assert.equal(result.disclosureRequired, true);
  assert.notEqual(result.statement, null);
});

/**
 * Proves a benefit worth more than the payment keeps the deduction at zero and raises one warning named
 * qpq.benefit-exceeds-payment for the gift.
 */
test("evaluate benefit exceeds payment deductible zero and warning", () => {
  const result = QuidProQuo.evaluate(
    gift({ amountMinor: 5000, benefits: [benefit({ description: "A signed book", fairMarketValueMinor: 9000 })] }),
    StatementTexts.pub1771,
    false,
  );

  assert.equal(result.deductibleMinor, 0);
  assert.equal(result.findings.length, 1);
  assert.equal(result.findings[0].code, "qpq.benefit-exceeds-payment");
  assert.equal(result.findings[0].severity, "warning");
  assert.equal(result.findings[0].subjectId, "gift-1");
});

/**
 * Proves an insubstantial benefit is not disclosed and not subtracted: the whole payment stays deductible and the
 * benefit value counts as zero.
 */
test("evaluate only insubstantial no disclosure full deduction", () => {
  const result = QuidProQuo.evaluate(
    gift({ amountMinor: 10000, benefits: [benefit({ description: "A bookmark", fairMarketValueMinor: 5000, isInsubstantial: true })] }),
    StatementTexts.pub1771,
    false,
  );

  assert.equal(result.disclosureRequired, false);
  assert.equal(result.statement, null);
  assert.equal(result.deductibleMinor, 10000);
  assert.equal(result.benefitValueMinor, 0);
});

/**
 * Proves a substantial benefit without a value fails fast with the exact message that names the gift and the benefit.
 */
test("evaluate missing value throws naming gift", () => {
  assert.throws(
    () => QuidProQuo.evaluate(
      gift({ amountMinor: 10000, benefits: [benefit({ fairMarketValueMinor: null })] }),
      StatementTexts.pub1771,
      false,
    ),
    {
      name: "TypeError",
      message: "Gift gift-1 benefit 'A concert ticket' needs fairMarketValueMinor.",
    },
  );
});

/**
 * Proves a payment under the threshold still has its deduction reduced by the benefit, because Publication 526 applies
 * to every payment even when no disclosure is due.
 */
test("evaluate below threshold with benefit reduces deductible without disclosure", () => {
  const result = QuidProQuo.evaluate(
    gift({ amountMinor: 5000, benefits: [benefit({ fairMarketValueMinor: 1000 })] }),
    StatementTexts.pub1771,
    false,
  );

  assert.equal(result.disclosureRequired, false);
  assert.equal(result.deductibleMinor, 4000);
});

/**
 * Proves an intangible religious benefit is not goods or services at a religious organization: no disclosure and no
 * subtraction.
 */
test("evaluate religious intangible at religious org not disclosed", () => {
  const result = QuidProQuo.evaluate(
    gift({
      amountMinor: 10000,
      benefits: [benefit({ description: "A religious ceremony", fairMarketValueMinor: 4000, isIntangibleReligious: true })],
    }),
    StatementTexts.pub1771,
    true,
  );

  assert.equal(result.disclosureRequired, false);
  assert.equal(result.benefitValueMinor, 0);
  assert.equal(result.deductibleMinor, 10000);
});

/**
 * Proves the same benefit is ordinary goods or services at a non-religious organization, so the disclosure is required
 * and the value is subtracted.
 */
test("evaluate religious intangible at non religious org disclosed", () => {
  const result = QuidProQuo.evaluate(
    gift({
      amountMinor: 10000,
      benefits: [benefit({ description: "A religious ceremony", fairMarketValueMinor: 4000, isIntangibleReligious: true })],
    }),
    StatementTexts.pub1771,
    false,
  );

  assert.equal(result.disclosureRequired, true);
  assert.equal(result.benefitValueMinor, 4000);
  assert.equal(result.deductibleMinor, 6000);
});

/**
 * Proves a non-cash gift is rejected with the exact message, because only a cash payment is bordered by a value.
 */
test("evaluate non cash gift throws", () => {
  const piano = gift({
    kind: "nonCash",
    amountMinor: null,
    description: "A used piano",
    nonCashCategory: "property",
  });

  assert.throws(
    () => QuidProQuo.evaluate(piano, StatementTexts.pub1771, false),
    {
      name: "TypeError",
      message: "Gift gift-1 quid pro quo needs a cash-type gift with amountMinor.",
    },
  );
});

/**
 * Proves both required arguments are checked, so no result is built from a null.
 */
test("evaluate null arguments throw", () => {
  const cash = gift({ amountMinor: 10000, benefits: [benefit()] });

  assert.throws(() => QuidProQuo.evaluate(null, StatementTexts.pub1771, false), TypeError);
  assert.throws(() => QuidProQuo.evaluate(cash, null, false), TypeError);
});
