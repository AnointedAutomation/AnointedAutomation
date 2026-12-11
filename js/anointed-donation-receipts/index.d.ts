// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

export type GiftKindValue = "none" | "cash" | "check" | "card" | "ach" | "noncash";

/**
 * Gift kinds, matching AnointedAutomation.DonationReceipts.GiftKind. "none" is the undetermined value and is rejected
 * by Gift; cash, check, card and ach are the cash-type kinds.
 */
export const GiftKind: {
  readonly None: "none";
  readonly Cash: "cash";
  readonly Check: "check";
  readonly Card: "card";
  readonly Ach: "ach";
  readonly NonCash: "noncash";
};

export type NonCashCategoryValue = "none" | "vehicle" | "securities" | "property" | "other";

/**
 * What kind of property a non-cash gift is. "none" is the undetermined value and is rejected for a non-cash Gift.
 */
export const NonCashCategory: {
  readonly None: "none";
  readonly Vehicle: "vehicle";
  readonly Securities: "securities";
  readonly Property: "property";
  readonly Other: "other";
};

export type ReceiptSeverityValue = "none" | "info" | "warning" | "error";

/**
 * Severity values. "none" is the undetermined value and is never produced by a rule.
 */
export const ReceiptSeverity: {
  readonly None: "none";
  readonly Info: "info";
  readonly Warning: "warning";
  readonly Error: "error";
};

export interface PostalAddressFields {
  line1: string;
  line2?: string | null;
  city: string;
  region: string;
  postalCode: string;
  countryCode: string;
}

/** A postal address as it is printed on a receipt or a year-end statement. */
export class PostalAddress {
  constructor(fields: PostalAddressFields);
  readonly line1: string;
  readonly line2?: string | null;
  readonly city: string;
  readonly region: string;
  readonly postalCode: string;
  readonly countryCode: string;
}

export interface OrganizationFields {
  legalName: string;
  ein: string;
  address: PostalAddress;
  isReligiousOrg: boolean;
  signerName?: string | null;
  signerTitle?: string | null;
}

/**
 * The charity that issues the acknowledgment. Throws a TypeError unless legalName is set and ein matches NN-NNNNNNN.
 */
export class Organization {
  constructor(fields: OrganizationFields);
  readonly legalName: string;
  readonly ein: string;
  readonly address: PostalAddress;
  readonly isReligiousOrg: boolean;
  readonly signerName?: string | null;
  readonly signerTitle?: string | null;
}

export interface DonorFields {
  id: string;
  displayName: string;
  familyName: string;
  address: PostalAddress;
  emails: string[];
  householdId?: string | null;
}

/**
 * The person or household a gift is acknowledged to. Throws a TypeError unless id and displayName are set.
 */
export class Donor {
  constructor(fields: DonorFields);
  readonly id: string;
  readonly displayName: string;
  readonly familyName: string;
  readonly address: PostalAddress;
  readonly emails: string[];
  readonly householdId?: string | null;
}

export interface GiftBenefitFields {
  description: string;
  fairMarketValueMinor?: number | null;
  isInsubstantial: boolean;
  /** True for an intangible religious benefit, such as a religious ceremony. */
  isIntangibleReligious: boolean;
}

/** Something the donor received in return for a gift. */
export class GiftBenefit {
  constructor(fields: GiftBenefitFields);
  readonly description: string;
  readonly fairMarketValueMinor?: number | null;
  readonly isInsubstantial: boolean;
  readonly isIntangibleReligious: boolean;
}

export interface GiftFields {
  id: string;
  donorId: string;
  /** A YYYY-MM-DD calendar date. */
  date: string;
  kind: GiftKindValue;
  /** Integer minor units of currency, or null/undefined for a non-cash gift. */
  amountMinor?: number | null;
  /** A three-letter upper-case ISO 4217 code. */
  currency: string;
  description?: string | null;
  nonCashCategory?: NonCashCategoryValue;
  fundOrNote?: string | null;
  benefits: GiftBenefit[];
}

/**
 * One gift. Throws a TypeError when a field is missing or contradicts the gift kind: a cash-type gift needs an integer
 * amountMinor, a non-cash gift must not have one and needs a description and a nonCashCategory.
 */
export class Gift {
  constructor(fields: GiftFields);
  readonly id: string;
  readonly donorId: string;
  readonly date: string;
  readonly kind: GiftKindValue;
  readonly amountMinor?: number | null;
  readonly currency: string;
  readonly description?: string | null;
  readonly nonCashCategory?: NonCashCategoryValue;
  readonly fundOrNote?: string | null;
  readonly benefits: GiftBenefit[];
}

export interface ReceiptFindingFields {
  code: string;
  severity: ReceiptSeverityValue;
  message: string;
  subjectId?: string | null;
}

/** One machine-readable result: a stable code, a severity, a message and the gift or donor it concerns. */
export class ReceiptFinding {
  constructor(fields: ReceiptFindingFields);
  readonly code: string;
  readonly severity: ReceiptSeverityValue;
  readonly message: string;
  readonly subjectId?: string | null;
  toString(): string;
}

export interface FixedClockFields {
  /** A YYYY-MM-DD calendar date. */
  today: string;
}

/** A clock that always answers the same date. */
export class FixedClock {
  constructor(fields: FixedClockFields);
  today(): string;
}
