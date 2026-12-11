// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Gift kinds, matching AnointedAutomation.DonationReceipts.GiftKind. "none" is the undetermined value and is rejected
 * by Gift; cash, check, card and ach are the cash-type kinds.
 */
export const GiftKind = Object.freeze({
  None: "none",
  Cash: "cash",
  Check: "check",
  Card: "card",
  Ach: "ach",
  NonCash: "noncash",
});

/**
 * What kind of property a non-cash gift is, matching AnointedAutomation.DonationReceipts.NonCashCategory. "none" is
 * the undetermined value and is rejected for a non-cash Gift.
 */
export const NonCashCategory = Object.freeze({
  None: "none",
  Vehicle: "vehicle",
  Securities: "securities",
  Property: "property",
  Other: "other",
});

/**
 * Severity values, matching AnointedAutomation.DonationReceipts.ReceiptSeverity. "none" is the undetermined value and
 * is never produced by a rule.
 */
export const ReceiptSeverity = Object.freeze({
  None: "none",
  Info: "info",
  Warning: "warning",
  Error: "error",
});

const EIN_PATTERN = /^\d{2}-\d{7}$/;
const CURRENCY_PATTERN = /^[A-Z]{3}$/;
const ISO_DATE_PATTERN = /^\d{4}-\d{2}-\d{2}$/;

const GIFT_KINDS = Object.values(GiftKind);
const SEVERITIES = Object.values(ReceiptSeverity);

/**
 * True when value is a YYYY-MM-DD string that names a real calendar date (2026-02-30 is not one).
 *
 * @param {unknown} value The value to check.
 * @returns {boolean} True for a real calendar date in YYYY-MM-DD form.
 */
function isCalendarDate(value) {
  if (typeof value !== "string" || !ISO_DATE_PATTERN.test(value)) {
    return false;
  }
  const parts = value.split("-").map(Number);
  const date = new Date(Date.UTC(parts[0], parts[1] - 1, parts[2]));
  return date.getUTCFullYear() === parts[0]
    && date.getUTCMonth() === parts[1] - 1
    && date.getUTCDate() === parts[2];
}

/**
 * Throws unless the organization has a legal name and an NN-NNNNNNN EIN.
 *
 * @param {Organization} organization The organization to check.
 */
function validateOrganization(organization) {
  if (typeof organization.legalName !== "string" || organization.legalName.trim() === "") {
    throw new TypeError("Organization legalName is required.");
  }
  if (typeof organization.ein !== "string" || !EIN_PATTERN.test(organization.ein)) {
    throw new TypeError("Organization ein must match NN-NNNNNNN.");
  }
}

/**
 * Throws unless the donor has an id and a display name.
 *
 * @param {Donor} donor The donor to check.
 */
function validateDonor(donor) {
  if (typeof donor.id !== "string" || donor.id.trim() === "") {
    throw new TypeError("Donor id is required.");
  }
  if (typeof donor.displayName !== "string" || donor.displayName.trim() === "") {
    throw new TypeError(`Donor ${donor.id} displayName is required.`);
  }
}

/**
 * Throws unless the gift is internally consistent: a cash-type gift needs an amount, a non-cash gift must not have one
 * and needs a description and a category.
 *
 * @param {Gift} gift The gift to check.
 */
function validateGift(gift) {
  if (typeof gift.id !== "string" || gift.id.trim() === "") {
    throw new TypeError("Gift id is required.");
  }
  if (typeof gift.currency !== "string" || !CURRENCY_PATTERN.test(gift.currency)) {
    throw new TypeError(`Gift ${gift.id} currency must be a 3-letter upper-case ISO 4217 code.`);
  }
  if (gift.kind === GiftKind.None || !GIFT_KINDS.includes(gift.kind)) {
    throw new TypeError(`Gift ${gift.id} kind is required.`);
  }
  if (!isCalendarDate(gift.date)) {
    throw new TypeError(`Gift ${gift.id} date must be a YYYY-MM-DD calendar date.`);
  }

  const hasAmount = gift.amountMinor !== null && gift.amountMinor !== undefined;
  if (hasAmount && !Number.isSafeInteger(gift.amountMinor)) {
    throw new TypeError(`Gift ${gift.id} amountMinor must be an integer number of minor units.`);
  }
  if (hasAmount && gift.amountMinor < 0) {
    throw new TypeError(`Gift ${gift.id} amountMinor must not be negative.`);
  }

  const isCashType = gift.kind === GiftKind.Cash
    || gift.kind === GiftKind.Check
    || gift.kind === GiftKind.Card
    || gift.kind === GiftKind.Ach;
  if (isCashType && !hasAmount) {
    throw new TypeError(`Gift ${gift.id} is a cash-type gift and needs amountMinor.`);
  }
  if (gift.kind === GiftKind.NonCash && hasAmount) {
    throw new TypeError(`Gift ${gift.id} is non-cash and must not have amountMinor.`);
  }
  if (gift.kind === GiftKind.NonCash && (typeof gift.description !== "string" || gift.description.trim() === "")) {
    throw new TypeError(`Gift ${gift.id} is non-cash and needs a description.`);
  }
  if (gift.kind === GiftKind.NonCash && gift.nonCashCategory === NonCashCategory.None) {
    throw new TypeError(`Gift ${gift.id} is non-cash and needs a nonCashCategory.`);
  }

  for (const benefit of gift.benefits) {
    const hasValue = benefit.fairMarketValueMinor !== null && benefit.fairMarketValueMinor !== undefined;
    if (hasValue && benefit.fairMarketValueMinor < 0) {
      throw new TypeError(`Gift ${gift.id} benefit fairMarketValueMinor must not be negative.`);
    }
  }
}

/**
 * A postal address as it is printed on a receipt or a year-end statement. Free text on purpose: no geocoding and no
 * country data is bundled.
 */
export class PostalAddress {
  /**
   * @param {{ line1: string, line2?: string | null, city: string, region: string, postalCode: string, countryCode: string }} fields
   */
  constructor(fields) {
    this.line1 = fields.line1;
    this.line2 = fields.line2;
    this.city = fields.city;
    this.region = fields.region;
    this.postalCode = fields.postalCode;
    this.countryCode = fields.countryCode;
  }
}

/**
 * The charity that issues the acknowledgment: its legal name, employer identification number (EIN) and postal address,
 * plus the optional signer and the religious-organization flag IRS Publication 1771 refers to.
 */
export class Organization {
  /**
   * @param {{ legalName: string, ein: string, address: PostalAddress, isReligiousOrg: boolean, signerName?: string | null, signerTitle?: string | null }} fields
   */
  constructor(fields) {
    this.legalName = fields.legalName;
    this.ein = fields.ein;
    this.address = fields.address;
    this.isReligiousOrg = fields.isReligiousOrg;
    this.signerName = fields.signerName;
    this.signerTitle = fields.signerTitle;
    validateOrganization(this);
  }
}

/**
 * The person or household a gift is acknowledged to: an id from the caller's own system, the names printed on the
 * acknowledgment, the postal address, the email addresses and the optional household grouping.
 */
export class Donor {
  /**
   * @param {{ id: string, displayName: string, familyName: string, address: PostalAddress, emails: string[], householdId?: string | null }} fields
   */
  constructor(fields) {
    this.id = fields.id;
    this.displayName = fields.displayName;
    this.familyName = fields.familyName;
    this.address = fields.address;
    this.emails = fields.emails.slice();
    this.householdId = fields.householdId;
    validateDonor(this);
  }
}

/**
 * Something the donor received in return for a gift (a dinner, a book, an auction item). Later rules use it for the
 * quid pro quo disclosure of IRS Publication 1771; this package only carries the data.
 */
export class GiftBenefit {
  /**
   * @param {{ description: string, fairMarketValueMinor?: number | null, isInsubstantial: boolean, isIntangibleReligious: boolean }} fields
   */
  constructor(fields) {
    if (typeof fields.isIntangibleReligious !== "boolean") {
      throw new TypeError("GiftBenefit isIntangibleReligious must be a boolean.");
    }
    this.description = fields.description;
    this.fairMarketValueMinor = fields.fairMarketValueMinor;
    this.isInsubstantial = fields.isInsubstantial;
    this.isIntangibleReligious = fields.isIntangibleReligious;
  }
}

/**
 * One gift: the calendar date it was given, how it was given, the amount in integer minor units of the stated currency
 * for a cash-type gift, or a description and category for a non-cash gift.
 */
export class Gift {
  /**
   * @param {{
   *   id: string,
   *   donorId: string,
   *   date: string,
   *   kind: string,
   *   amountMinor?: number | null,
   *   currency: string,
   *   description?: string | null,
   *   nonCashCategory?: string,
   *   fundOrNote?: string | null,
   *   benefits: GiftBenefit[],
   * }} fields
   */
  constructor(fields) {
    this.id = fields.id;
    this.donorId = fields.donorId;
    this.date = fields.date;
    this.kind = fields.kind;
    this.amountMinor = fields.amountMinor;
    this.currency = fields.currency;
    this.description = fields.description;
    this.nonCashCategory = fields.nonCashCategory;
    this.fundOrNote = fields.fundOrNote;
    this.benefits = fields.benefits.slice();
    validateGift(this);
  }
}

/**
 * One machine-readable result: a stable code, a severity, a human message and the gift or donor it concerns. The shape
 * is the same as SeoFinding in @anointedautomation/anointed-seo.
 */
export class ReceiptFinding {
  /**
   * @param {{ code: string, severity: string, message: string, subjectId?: string | null }} fields
   */
  constructor(fields) {
    if (typeof fields.code !== "string" || fields.code.trim() === "") {
      throw new TypeError("A finding needs a code.");
    }
    if (fields.severity === ReceiptSeverity.None || !SEVERITIES.includes(fields.severity)) {
      throw new TypeError("A finding needs a severity.");
    }
    if (typeof fields.message !== "string" || fields.message.trim() === "") {
      throw new TypeError("A finding needs a message.");
    }
    this.code = fields.code;
    this.severity = fields.severity;
    this.message = fields.message;
    this.subjectId = fields.subjectId;
  }

  /**
   * @returns {string} The finding as "[severity] code: message (subjectId)".
   */
  toString() {
    return `[${this.severity}] ${this.code}: ${this.message}${this.subjectId ? ` (${this.subjectId})` : ""}`;
  }
}

/**
 * A clock that always answers the same date. Useful in tests and for reproducing an acknowledgment exactly.
 */
export class FixedClock {
  #today;

  /**
   * @param {{ today: string }} fields The calendar date the clock always answers, as YYYY-MM-DD.
   */
  constructor(fields) {
    if (!isCalendarDate(fields.today)) {
      throw new TypeError("FixedClock today must be a YYYY-MM-DD calendar date.");
    }
    this.#today = fields.today;
  }

  /**
   * @returns {string} The date the clock was created with.
   */
  today() {
    return this.#today;
  }
}
