// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import {
  Donor,
  FixedClock,
  Gift,
  GiftBenefit,
  InMemoryReceiptNumbering,
  Organization,
  PostalAddress,
  ReceiptOptions,
  StatementOptions,
  StatementTexts,
  HouseholdOptions,
} from "../src/index.js";

/**
 * The one address the examples share, so a test that groups donors by address has to say so.
 *
 * @param {object} overrides Fields to replace.
 * @returns {PostalAddress} The address.
 */
export function address(overrides = {}) {
  return new PostalAddress({
    line1: "1 Example Way",
    line2: null,
    city: "Exampleville",
    region: "EX",
    postalCode: "00000",
    countryCode: "US",
    ...overrides,
  });
}

/**
 * A valid organization, non-religious unless a test says otherwise.
 *
 * @param {object} overrides Fields to replace.
 * @returns {Organization} The organization.
 */
export function organization(overrides = {}) {
  return new Organization({
    legalName: "Example Charity",
    ein: "12-3456789",
    address: address(),
    isReligiousOrg: false,
    signerName: null,
    signerTitle: null,
    ...overrides,
  });
}

/**
 * A valid donor.
 *
 * @param {object} overrides Fields to replace.
 * @returns {Donor} The donor.
 */
export function donor(overrides = {}) {
  return new Donor({
    id: "donor-1",
    displayName: "Example Donor",
    familyName: "Donor",
    address: address(),
    emails: [],
    householdId: null,
    ...overrides,
  });
}

/**
 * A gift benefit.
 *
 * @param {object} overrides Fields to replace.
 * @returns {GiftBenefit} The benefit.
 */
export function benefit(overrides = {}) {
  return new GiftBenefit({
    description: "A concert ticket",
    fairMarketValueMinor: 4000,
    isInsubstantial: false,
    isIntangibleReligious: false,
    ...overrides,
  });
}

/**
 * A valid cash gift of 125.00 unless a test says otherwise.
 *
 * @param {object} overrides Fields to replace.
 * @returns {Gift} The gift.
 */
export function gift(overrides = {}) {
  return new Gift({
    id: "gift-1",
    donorId: "donor-1",
    date: "2026-12-01",
    kind: "cash",
    amountMinor: 12500,
    currency: "USD",
    description: null,
    nonCashCategory: "none",
    fundOrNote: null,
    benefits: [],
    ...overrides,
  });
}

/**
 * A clock fixed to 2027-01-15.
 *
 * @param {string} today The date the clock answers.
 * @returns {FixedClock} The clock.
 */
export function clock(today = "2027-01-15") {
  return new FixedClock({ today });
}

/**
 * Receipt numbering starting at R-000001.
 *
 * @returns {InMemoryReceiptNumbering} The numbering.
 */
export function numbering() {
  return new InMemoryReceiptNumbering({ prefix: "R-", start: 1 });
}

/**
 * Receipt options with the Publication 1771 texts.
 *
 * @param {object} overrides Fields to replace.
 * @returns {ReceiptOptions} The options.
 */
export function receiptOptions(overrides = {}) {
  return new ReceiptOptions({
    texts: StatementTexts.pub1771,
    clock: clock(),
    numbering: numbering(),
    donorFilingDeadline: null,
    ...overrides,
  });
}

/**
 * Statement options with the Publication 1771 texts and no grouping switches on.
 *
 * @param {object} overrides Fields to replace.
 * @returns {StatementOptions} The options.
 */
export function statementOptions(overrides = {}) {
  return new StatementOptions({
    texts: StatementTexts.pub1771,
    clock: clock(),
    numbering: numbering(),
    households: new HouseholdOptions({
      groupByAddress: false,
      mergeBySharedEmail: false,
      stripPlusTag: false,
      doNotMerge: [],
    }),
    donorFilingDeadline: null,
    ...overrides,
  });
}
