// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import {
  Donor,
  FixedClock,
  Gift,
  GiftBenefit,
  GiftKind,
  HtmlReceiptTemplate,
  InMemoryReceiptNumbering,
  NonCashCategory,
  Organization,
  PostalAddress,
  ReceiptBuilder,
  ReceiptPath,
  ReceiptSeverity,
  StatementTexts,
  TemplateSections,
  acknowledgmentFor,
  quidProQuoFor,
  usd,
} from "../src/index.js";

function address() {
  return new PostalAddress({ line1: "1 Example Way", line2: null, city: "Exampleville", region: "EX", postalCode: "00000", countryCode: "US" });
}

function organization(isReligiousOrg = false) {
  return new Organization({ legalName: "Example Charity", ein: "12-3456789", address: address(), isReligiousOrg, signerName: null, signerTitle: null });
}

function donor(id = "donor-1") {
  return new Donor({ id, displayName: "Example Donor", familyName: "Donor", address: address(), emails: [], householdId: null });
}

function gift(fields = {}) {
  return new Gift({
    id: "gift-1",
    donorId: "donor-1",
    date: "2026-12-01",
    kind: GiftKind.Cash,
    amountMinor: 12500,
    currency: "USD",
    description: null,
    nonCashCategory: NonCashCategory.None,
    fundOrNote: null,
    benefits: [],
    ...fields,
  });
}

function options(issuedOn = "2027-01-15", donorFilingDeadline = null) {
  return {
    texts: StatementTexts.Pub1771,
    clock: new FixedClock({ today: issuedOn }),
    numbering: new InMemoryReceiptNumbering({ prefix: "R-", start: 1 }),
    donorFilingDeadline,
  };
}

const template = new HtmlReceiptTemplate({ sections: TemplateSections.Default, language: "en" });

function benefit(description, valueMinor, isInsubstantial = false, isIntangibleReligious = false) {
  return new GiftBenefit({ description, fairMarketValueMinor: valueMinor, isInsubstantial, isIntangibleReligious });
}

/**
 * Proves 249.99 is Recommended and carries the exact no goods or services statement, matching the .NET package.
 */
test("receipt 24999 is recommended", () => {
  const receipt = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 24999 }), options());

  assert.equal(receipt.acknowledgment, "recommended");
  assert.equal(receipt.statement, "No goods or services were provided in exchange for this contribution.");
  assert.equal(receipt.path, ReceiptPath.Standard);
  assert.equal(receipt.receiptNumber, "R-000001");
});

/**
 * Proves exactly 250.00 is Required, because the IRS threshold is "250 or more".
 */
test("receipt 25000 is required", () => {
  const receipt = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 25000 }), options());

  assert.equal(receipt.acknowledgment, "required");
});

/**
 * Proves the acknowledgment level is judged per gift, and a non-cash gift is always Required.
 */
test("receipt non-cash is required and has no amount", () => {
  const receipt = ReceiptBuilder.build(
    organization(),
    donor(),
    gift({ kind: GiftKind.NonCash, amountMinor: null, description: "A used piano", nonCashCategory: NonCashCategory.Property }),
    options(),
  );

  assert.equal(acknowledgmentFor(gift({ kind: GiftKind.NonCash, amountMinor: null, description: "A used piano", nonCashCategory: NonCashCategory.Property })), "required");
  assert.equal(receipt.amountMinor, null);
  assert.equal(receipt.nonCashDescription, "Property: A used piano");
  assert.equal(receipt.path, ReceiptPath.NonCash);
  assert.doesNotMatch(receipt.toJson(), /\$/);
});

/**
 * Proves a 100.00 payment with a 40.00 benefit carries the disclosure, the split and the goods statement.
 */
test("receipt quid pro quo splits the payment", () => {
  const receipt = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 10000, benefits: [benefit("A concert ticket", 4000)] }), options());

  assert.equal(receipt.path, ReceiptPath.QuidProQuo);
  assert.equal(receipt.statement, "In exchange for this contribution, the organization provided A concert ticket with a good-faith estimated value of $40.00.");
  assert.equal(receipt.quidProQuoResult.paymentMinor, 10000);
  assert.equal(receipt.quidProQuoResult.benefitValueMinor, 4000);
  assert.equal(receipt.quidProQuoResult.deductibleMinor, 6000);
  assert.equal(receipt.quidProQuoResult.disclosure, "The amount of the contribution deductible for federal income tax purposes is limited to the excess of $100.00 over the value of goods or services provided, $40.00.");
  assert.equal(receipt.quidProQuoResult.deductibleText(), "$60.00");
});

/**
 * Proves exactly 75.00 needs no disclosure and one cent more does, the boundary the issue calls out.
 */
test("quid pro quo boundary is exactly 75 dollars", () => {
  const atBoundary = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 7500, benefits: [benefit("A mug", 1000)] }), options());
  const above = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 7501, benefits: [benefit("A mug", 1000)] }), options());

  assert.equal(atBoundary.path, ReceiptPath.QuidProQuo);
  assert.equal(atBoundary.quidProQuoResult, null);
  assert.equal(above.quidProQuoResult.deductibleMinor, 6501);
});

/**
 * Proves an insubstantial benefit neither routes the gift to quid pro quo nor reaches the statement.
 */
test("insubstantial benefit stays standard", () => {
  const receipt = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 10000, benefits: [benefit("A bookmark", 200, true)] }), options());

  assert.equal(receipt.path, ReceiptPath.Standard);
  assert.equal(receipt.statement, StatementTexts.Pub1771.noGoodsOrServices);
  assert.equal(receipt.quidProQuoResult, null);
});

/**
 * Proves only a religious organization with only intangible religious benefits gets the Publication 1771 statement.
 */
test("religious intangible benefit uses the religious statement", () => {
  const receipt = ReceiptBuilder.build(
    organization(true),
    donor(),
    gift({ amountMinor: 30000, benefits: [benefit("A religious ceremony", null, false, true)] }),
    options(),
  );
  const secular = ReceiptBuilder.build(
    organization(false),
    donor(),
    gift({ amountMinor: 30000, benefits: [benefit("A religious ceremony", 4000, false, true)] }),
    options(),
  );

  assert.equal(receipt.statement, StatementTexts.Pub1771.intangibleReligiousBenefits);
  assert.equal(receipt.path, ReceiptPath.Standard);
  assert.equal(secular.path, ReceiptPath.QuidProQuo);
  assert.notEqual(secular.statement, StatementTexts.Pub1771.intangibleReligiousBenefits);
});

/**
 * Proves a non-USD gift is rejected with the same message the .NET package throws, because the thresholds are USD.
 */
test("non-usd gift throws", () => {
  assert.throws(
    () => ReceiptBuilder.build(organization(), donor(), gift({ currency: "EUR" }), options()),
    (error) => error instanceof TypeError
      && error.message === "Gift gift-1 currency EUR is not USD; IRS receipt rules apply to USD only.",
  );
});

/**
 * Proves a gift acknowledged to another donor and a missing statement text are handled the way .NET handles them.
 */
test("wrong donor throws and an empty statement is an error finding", () => {
  assert.throws(
    () => ReceiptBuilder.build(organization(), donor("donor-2"), gift(), options()),
    (error) => error instanceof TypeError && error.message === "Gift gift-1 belongs to donor donor-1, not donor-2.",
  );

  const texts = new StatementTexts({
    noGoodsOrServices: " ",
    intangibleReligiousBenefits: StatementTexts.Pub1771.intangibleReligiousBenefits,
    goodsOrServicesProvided: StatementTexts.Pub1771.goodsOrServicesProvided,
    quidProQuo: StatementTexts.Pub1771.quidProQuo,
  });
  const receipt = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 30000 }), {
    texts,
    clock: new FixedClock({ today: "2027-05-01" }),
    numbering: new InMemoryReceiptNumbering({ prefix: "R-", start: 1 }),
    donorFilingDeadline: "2027-04-15",
  });

  assert.deepEqual(receipt.findings.map((finding) => finding.code), ["receipt.missing-statement", "receipt.timing"]);
  assert.equal(receipt.findings[0].severity, ReceiptSeverity.Error);
  assert.equal(receipt.findings[1].severity, ReceiptSeverity.Warning);
});

/**
 * Proves the timing rule is off without a filing deadline and on after one, matching the .NET message exactly.
 */
test("timing finding appears only after the filing deadline", () => {
  const off = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 30000 }), options("2027-05-01", null));
  const on = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 30000 }), options("2027-05-01", "2027-04-15"));

  assert.deepEqual(off.findings, []);
  assert.equal(on.findings.length, 1);
  assert.equal(on.findings[0].message, "Receipt for gift gift-1 was issued on 2027-05-01, after the donor's likely filing deadline of 2027-04-15.");
});

/**
 * Proves the money formatter groups thousands and pads cents the way the .NET formatter does, including negatives.
 */
test("money formatter matches the dotnet format", () => {
  assert.equal(usd(0), "$0.00");
  assert.equal(usd(5), "$0.05");
  assert.equal(usd(100000000), "$1,000,000.00");
  assert.equal(usd(-12500), "-$125.00");
});

/**
 * Proves the template prints the receipt fields, escapes markup, and adds no dollar amount to a non-cash receipt.
 */
test("template renders and escapes the receipt", () => {
  const escaped = new Donor({ id: "donor-1", displayName: "Example & <Donor>", familyName: "Donor", address: address(), emails: [], householdId: null });
  const receipt = ReceiptBuilder.build(organization(), escaped, gift(), options());

  const html = template.renderHtml(receipt);
  const text = template.renderText(receipt);

  assert.match(html, /<dd>Example &amp; &lt;Donor&gt;<\/dd>/);
  assert.doesNotMatch(html, /<Donor>/);
  assert.match(html, /<dd>\$125\.00<\/dd>/);
  assert.match(html, /<p>EIN 12-3456789<\/p>/);
  assert.match(text, /Receipt number: R-000001\n/);
  assert.match(text, /Goods or services: No goods or services were provided in exchange for this contribution\.\n/);
  assert.match(text, /EIN: 12-3456789\n$/);
});

/**
 * Proves a quid pro quo receipt prints the disclosure and the deductible amount in both forms.
 */
test("template prints the quid pro quo disclosure", () => {
  const receipt = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 10000, benefits: [benefit("A concert ticket", 4000)] }), options());

  assert.match(template.renderHtml(receipt), /<p>Deductible amount: \$60\.00<\/p>/);
  assert.match(template.renderText(receipt), /Deductible amount: \$60\.00\n/);
});

/**
 * Proves the same receipt renders the same HTML twice, and rejects a missing receipt.
 */
test("template is deterministic and validates its input", () => {
  const receipt = ReceiptBuilder.build(organization(), donor(), gift(), options());

  assert.equal(template.renderHtml(receipt), template.renderHtml(receipt));
  assert.throws(() => template.renderHtml(null), TypeError);
  assert.throws(() => template.renderText(null), TypeError);
});

/**
 * Proves the rule rejects an argument it cannot judge and a benefit without a value instead of guessing.
 */
test("rules reject bad input", () => {
  assert.throws(
    () => quidProQuoFor(gift({ amountMinor: 10000 }), [new GiftBenefit({ description: "A ticket", fairMarketValueMinor: null, isInsubstantial: false, isIntangibleReligious: false })], StatementTexts.Pub1771),
    (error) => error instanceof TypeError && error.message === "Gift gift-1 benefit 'A ticket' needs fairMarketValueMinor.",
  );
  assert.throws(() => acknowledgmentFor(null), TypeError);
  assert.equal(quidProQuoFor(gift({ kind: GiftKind.NonCash, amountMinor: null, description: "A piano", nonCashCategory: NonCashCategory.Property }), [benefit("A mug", 100)], StatementTexts.Pub1771), null);
});
