// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import {
  Donor,
  FixedClock,
  Gift,
  GiftBenefit,
  GiftKind,
  NonCashCategory,
  Organization,
  PostalAddress,
  ReceiptFinding,
  ReceiptSeverity,
} from "../src/index.js";

function address() {
  return new PostalAddress({ line1: "1 Example Way", line2: null, city: "Exampleville", region: "EX", postalCode: "00000", countryCode: "US" });
}

function gift(fields) {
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

/** Asserts that the call throws the same TypeError message the .NET stack throws. */
function throwsWithMessage(action, message) {
  assert.throws(action, (error) => error instanceof TypeError && error.message === message);
}

/**
 * Proves an EIN without the NN-NNNNNNN dash is rejected with the exact message the .NET stack throws.
 */
test("organization bad ein throws", () => {
  throwsWithMessage(
    () => new Organization({ legalName: "Example Charity", ein: "123456789", address: address(), isReligiousOrg: false }),
    "Organization ein must match NN-NNNNNNN.",
  );
});

/**
 * Proves a negative amount is rejected and the message names the gift id, not a generic field.
 */
test("gift negative amount throws", () => {
  throwsWithMessage(
    () => gift({ amountMinor: -1 }),
    "Gift gift-1 amountMinor must not be negative.",
  );
});

/**
 * Proves a cash-type gift without an amount is rejected instead of defaulting to zero.
 */
test("gift cash without amount throws", () => {
  throwsWithMessage(
    () => gift({ amountMinor: null }),
    "Gift gift-1 is a cash-type gift and needs amountMinor.",
  );
});

/**
 * Proves a non-cash gift carrying a cash amount is rejected, so the two cannot be mixed.
 */
test("gift non-cash with amount throws", () => {
  throwsWithMessage(
    () => gift({ kind: GiftKind.NonCash, amountMinor: 5000, description: "A used piano", nonCashCategory: NonCashCategory.Property }),
    "Gift gift-1 is non-cash and must not have amountMinor.",
  );
});

/**
 * Proves a non-cash gift without a description is rejected: the acknowledgment must say what was given.
 */
test("gift non-cash without description throws", () => {
  throwsWithMessage(
    () => gift({ kind: GiftKind.NonCash, amountMinor: null, description: null, nonCashCategory: NonCashCategory.Property }),
    "Gift gift-1 is non-cash and needs a description.",
  );
});

/**
 * Proves a lower-case currency is rejected: ISO 4217 codes are upper case, and no casing is silently fixed.
 */
test("gift lower case currency throws", () => {
  throwsWithMessage(
    () => gift({ currency: "usd" }),
    "Gift gift-1 currency must be a 3-letter upper-case ISO 4217 code.",
  );
});

/**
 * Proves the undetermined kind is rejected, so an unknown gift type never reaches a rule.
 */
test("gift none kind throws", () => {
  throwsWithMessage(
    () => gift({ kind: GiftKind.None }),
    "Gift gift-1 kind is required.",
  );
});

/**
 * Proves a benefit with a negative fair market value is rejected and the message names the gift.
 */
test("benefit negative value throws", () => {
  const benefits = [new GiftBenefit({ description: "A dinner", fairMarketValueMinor: -1, isInsubstantial: false, isIntangibleReligious: false })];

  throwsWithMessage(
    () => gift({ benefits }),
    "Gift gift-1 benefit fairMarketValueMinor must not be negative.",
  );
});

/**
 * Proves a donor without an id is rejected before any message tries to name it.
 */
test("donor empty id throws", () => {
  throwsWithMessage(
    () => new Donor({ id: "", displayName: "Example Donor", familyName: "Donor", address: address(), emails: [] }),
    "Donor id is required.",
  );
});

/**
 * Proves a valid cash gift is kept exactly as given: every property and the copied lists match the input.
 */
test("gift valid keeps fields", () => {
  const benefits = [new GiftBenefit({ description: "A dinner", fairMarketValueMinor: 2500, isInsubstantial: false, isIntangibleReligious: false })];
  const valid = new Gift({
    id: "gift-1",
    donorId: "donor-1",
    date: "2026-12-01",
    kind: GiftKind.Cash,
    amountMinor: 12500,
    currency: "USD",
    description: null,
    nonCashCategory: NonCashCategory.None,
    fundOrNote: "General fund",
    benefits,
  });

  assert.equal(valid.id, "gift-1");
  assert.equal(valid.donorId, "donor-1");
  assert.equal(valid.date, "2026-12-01");
  assert.equal(valid.kind, GiftKind.Cash);
  assert.equal(valid.amountMinor, 12500);
  assert.equal(valid.currency, "USD");
  assert.equal(valid.description, null);
  assert.equal(valid.nonCashCategory, NonCashCategory.None);
  assert.equal(valid.fundOrNote, "General fund");
  assert.equal(valid.benefits.length, 1);
  assert.equal(valid.benefits[0].description, "A dinner");
  assert.equal(valid.benefits[0].fairMarketValueMinor, 2500);
  assert.equal(valid.benefits[0].isInsubstantial, false);
  assert.equal(valid.benefits[0].isIntangibleReligious, false);
});

/**
 * Proves a benefit carries the intangible religious flag, so a religious organization can use the Publication 1771
 * statement, and that a missing flag is rejected rather than silently read as false.
 */
test("gift benefit keeps intangible religious flag", () => {
  const benefit = new GiftBenefit({ description: "A religious ceremony", fairMarketValueMinor: null, isInsubstantial: false, isIntangibleReligious: true });

  assert.equal(benefit.isIntangibleReligious, true);
  throwsWithMessage(
    () => new GiftBenefit({ description: "A religious ceremony", fairMarketValueMinor: null, isInsubstantial: false }),
    "GiftBenefit isIntangibleReligious must be a boolean.",
  );
});

/**
 * Proves the fixed clock answers exactly the date it was created with, not the system clock.
 */
test("fixed clock today returns given date", () => {
  const clock = new FixedClock({ today: "2026-12-31" });

  assert.equal(clock.today(), "2026-12-31");
});

/**
 * Proves the other validated models keep their fields, so validation never rewrites input.
 */
test("valid models keep fields", () => {
  const organization = new Organization({ legalName: "Example Charity", ein: "12-3456789", address: address(), isReligiousOrg: false });
  const donor = new Donor({ id: "donor-1", displayName: "Example Donor", familyName: "Donor", address: address(), emails: [] });

  assert.equal(organization.legalName, "Example Charity");
  assert.equal(organization.ein, "12-3456789");
  assert.equal(organization.isReligiousOrg, false);
  assert.equal(donor.id, "donor-1");
  assert.equal(donor.displayName, "Example Donor");
  assert.deepEqual(donor.emails, []);
  assert.equal(donor.householdId, undefined);
});

/**
 * Proves a finding reports through the shared severity shape and renders the readable line.
 */
test("receipt finding keeps its code and severity", () => {
  const finding = new ReceiptFinding({ code: "gift.amount.missing", severity: ReceiptSeverity.Error, message: "The gift has no amount.", subjectId: "gift-1" });

  assert.equal(finding.code, "gift.amount.missing");
  assert.equal(finding.severity, ReceiptSeverity.Error);
  assert.equal(finding.toString(), "[error] gift.amount.missing: The gift has no amount. (gift-1)");
  throwsWithMessage(
    () => new ReceiptFinding({ code: "", severity: ReceiptSeverity.Error, message: "A message." }),
    "A finding needs a code.",
  );
});
