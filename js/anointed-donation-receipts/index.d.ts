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

export type AcknowledgmentLevelValue = "none" | "recommended" | "required";

/**
 * How much a gift needs a written acknowledgment. "none" is the undetermined value and is never returned.
 */
export const AcknowledgmentLevel: {
  readonly None: "none";
  readonly Recommended: "recommended";
  readonly Required: "required";
};

export type ReceiptPathValue = "none" | "standard" | "quidProQuo" | "nonCash";

/**
 * Which rule path produced a receipt. "none" is the undetermined value and is never returned.
 */
export const ReceiptPath: {
  readonly None: "none";
  readonly Standard: "standard";
  readonly QuidProQuo: "quidProQuo";
  readonly NonCash: "nonCash";
};

/**
 * The dollar thresholds the IRS sets, matching AnointedAutomation.DonationReceipts.Rules.IrsRules. They are legal facts,
 * not tunables.
 */
export const IrsRules: {
  /** 250.00 dollars, the amount at or above which a donor needs a contemporaneous written acknowledgment. */
  readonly AcknowledgmentThresholdMinor: 25000;
  /** 75.00 dollars, the payment over which a quid pro quo contribution must be disclosed. */
  readonly QuidProQuoThresholdMinor: 7500;
};

export interface StatementTextsFields {
  noGoodsOrServices: string;
  intangibleReligiousBenefits: string;
  goodsOrServicesProvided: string;
  quidProQuo: string;
}

/**
 * The statement texts a receipt can carry. The library hides no default: the caller passes a table, and
 * StatementTexts.Pub1771 is the wording IRS Publication 1771 prints.
 */
export class StatementTexts {
  constructor(fields: StatementTextsFields);
  readonly noGoodsOrServices: string;
  readonly intangibleReligiousBenefits: string;
  readonly goodsOrServicesProvided: string;
  readonly quidProQuo: string;
  static readonly Pub1771: StatementTexts;
}

/** Formats integer minor units as "$1,234.56", locale-free, matching MoneyFormat.Usd. */
export function usd(minor: number): string;

/**
 * Decides whether one gift needs a written acknowledgment: "required" at 250.00 or more and for every non-cash gift,
 * otherwise "recommended".
 */
export function acknowledgmentFor(gift: Gift): AcknowledgmentLevelValue;

export interface QuidProQuoResultFields {
  paymentMinor: number;
  benefitValueMinor: number;
  disclosure: string;
}

/**
 * The quid pro quo disclosure of one payment: what the donor paid, the good-faith value of what the donor received, the
 * deductible part and the exact disclosure text.
 */
export class QuidProQuoResult {
  constructor(fields: QuidProQuoResultFields);
  readonly paymentMinor: number;
  readonly benefitValueMinor: number;
  /** The payment minus the benefit value, never below zero. */
  readonly deductibleMinor: number;
  readonly disclosure: string;
  deductibleText(): string;
}

/**
 * Decides whether a gift needs the quid pro quo disclosure and, when it does, splits the payment; null when no
 * disclosure is required.
 */
export function quidProQuoFor(gift: Gift, reportableBenefits: GiftBenefit[], texts: StatementTexts): QuidProQuoResult | null;

/** The only thing ReceiptBuilder reads from a clock: today as a YYYY-MM-DD date. */
export interface ClockLike {
  today(): string;
}

/** The only thing ReceiptBuilder reads from a numbering: the next receipt number. */
export interface NumberingLike {
  next(): string;
}

export interface ReceiptOptionsFields {
  texts: StatementTexts;
  clock: ClockLike;
  numbering: NumberingLike;
  /** The donor's filing deadline; null or omitted turns the timing finding off. */
  donorFilingDeadline?: string | null;
}

export interface InMemoryReceiptNumberingFields {
  prefix: string;
  start: number;
}

/** A numbering that keeps its counter in memory: the prefix plus the number padded to six digits. */
export class InMemoryReceiptNumbering implements NumberingLike {
  constructor(fields: InMemoryReceiptNumberingFields);
  next(): string;
}

export interface ReceiptFields {
  receiptNumber: string;
  issuedOn: string;
  organizationName: string;
  organizationEin: string;
  donorId: string;
  donorName: string;
  giftId: string;
  giftDate: string;
  amountMinor: number | null;
  nonCashDescription: string | null;
  acknowledgment: AcknowledgmentLevelValue;
  path: ReceiptPathValue;
  statement: string;
  quidProQuoResult: QuidProQuoResult | null;
  findings: ReceiptFinding[];
}

/** The written acknowledgment of one gift as data. It carries no HTML; a template renders it. */
export class Receipt {
  constructor(fields: ReceiptFields);
  readonly receiptNumber: string;
  readonly issuedOn: string;
  readonly organizationName: string;
  readonly organizationEin: string;
  readonly donorId: string;
  readonly donorName: string;
  readonly giftId: string;
  readonly giftDate: string;
  readonly amountMinor: number | null;
  readonly nonCashDescription: string | null;
  readonly acknowledgment: AcknowledgmentLevelValue;
  readonly path: ReceiptPathValue;
  readonly statement: string;
  readonly quidProQuoResult: QuidProQuoResult | null;
  /** The findings the rules produced, ordered by code. */
  readonly findings: ReceiptFinding[];
  /** The same JSON the .NET Receipt.ToJson writes. */
  toJson(): string;
}

/** Turns one gift into the written acknowledgment a donor keeps. */
export const ReceiptBuilder: {
  build(organization: Organization, donor: Donor, gift: Gift, options: ReceiptOptionsFields): Receipt;
};

/** Escapes a value for HTML; a null value becomes empty text. */
export function escapeHtml(value: string | null | undefined): string;

/**
 * The two parts of a document a caller may reword, matching TemplateSections in the .NET package. Each part is an HTML
 * fragment that may carry `{organizationName}`, `{organizationEin}`, `{signerName}`, `{signerTitle}` and `{issuedOn}`.
 */
export class TemplateSections {
  constructor(fields: { header: string; footer: string });
  readonly header: string;
  readonly footer: string;
  /** The header and footer the package ships; pass it explicitly. */
  static readonly Default: TemplateSections;
}

/** Substitutes `{name}` tokens in one text in a single pass; an unknown token throws. */
export const TokenReplacer: {
  replace(template: string, values: Record<string, string>): string;
};

/** The reference renderer: the HTML as UTF-8 bytes, with nothing added. */
export const PassThroughHtmlRenderer: {
  render(html: string): Uint8Array;
};

/**
 * The stock layout for receipts and year-end statements: a self-contained HTML document and a plain-text body that
 * print the same data in the same order. Every value is escaped and no clock is read, so the same document renders
 * the same bytes. The header and footer are the TemplateSections the caller passes explicitly.
 */
export class HtmlReceiptTemplate {
  constructor(fields: { sections: TemplateSections; language: string });
  readonly sections: TemplateSections;
  readonly language: string;
  renderHtml(document: Receipt | YearEndStatement): string;
  renderText(document: Receipt | YearEndStatement): string;
}

export interface YearEndLineFields {
  receiptNumber: string;
  giftDate: string;
  amountMinor: number | null;
  nonCashDescription: string | null;
  statement: string;
}

/** One gift on a year-end statement. */
export class YearEndLine {
  constructor(fields: YearEndLineFields);
  readonly receiptNumber: string;
  readonly giftDate: string;
  readonly amountMinor: number | null;
  readonly nonCashDescription: string | null;
  readonly statement: string;
}

export interface YearEndStatementFields {
  year: number;
  organizationName: string;
  organizationEin: string;
  donorId: string;
  donorName: string;
  lines: YearEndLine[];
  totalCashMinor: number;
  nonCashGiftCount: number;
  statement: string;
  findings: ReceiptFinding[];
}

/** A year-end statement for one donor and one calendar year. */
export class YearEndStatement {
  constructor(fields: YearEndStatementFields);
  readonly year: number;
  readonly organizationName: string;
  readonly organizationEin: string;
  readonly donorId: string;
  readonly donorName: string;
  readonly totalCashMinor: number;
  readonly nonCashGiftCount: number;
  readonly statement: string;
  /** The gifts in the year, ordered by gift date and then receipt number. */
  readonly lines: YearEndLine[];
  /** The findings, ordered by code and subject. */
  readonly findings: ReceiptFinding[];
  /** The same JSON the .NET YearEndStatement.ToJson writes. */
  toJson(): string;
}

/** Builds the year-end statement for one donor and one calendar year from the receipts already issued. */
export const YearEndStatementBuilder: {
  build(organization: Organization, donor: Donor, receipts: Receipt[], year: number): YearEndStatement;
};

export type HouseholdJoinReasonValue = "none" | "primary" | "householdId" | "sharedEmail" | "addressAndFamilyName";

/** Why a donor belongs to a household. "none" is the undetermined value and a member never reports it. */
export const HouseholdJoinReason: {
  readonly None: "none";
  readonly Primary: "primary";
  readonly HouseholdId: "householdId";
  readonly SharedEmail: "sharedEmail";
  readonly AddressAndFamilyName: "addressAndFamilyName";
};

export interface HouseholdMemberFields {
  donor: Donor;
  reason: HouseholdJoinReasonValue;
}

/** One donor in a household together with the reason the resolver joined it. */
export class HouseholdMember {
  constructor(fields: HouseholdMemberFields);
  readonly donor: Donor;
  readonly reason: HouseholdJoinReasonValue;
}

export interface HouseholdFields {
  id: string;
  primary: Donor;
  members: HouseholdMember[];
}

/** Donors the resolver treats as one statement recipient. */
export class Household {
  constructor(fields: HouseholdFields);
  readonly id: string;
  readonly primary: Donor;
  /** Every member, sorted by donor id. */
  readonly members: HouseholdMember[];
}

export interface HouseholdOptionsFields {
  groupByAddress: boolean;
  mergeBySharedEmail: boolean;
  stripPlusTag: boolean;
  doNotMerge: Array<[string, string]>;
}

/** The rules HouseholdResolver applies. Every setting is required, so no grouping happens by accident. */
export class HouseholdOptions {
  constructor(fields: HouseholdOptionsFields);
  readonly groupByAddress: boolean;
  readonly mergeBySharedEmail: boolean;
  readonly stripPlusTag: boolean;
  readonly doNotMerge: Array<[string, string]>;
}

export interface HouseholdResultFields {
  households: Household[];
  findings: ReceiptFinding[];
}

/** What HouseholdResolver.resolve found. */
export class HouseholdResult {
  constructor(fields: HouseholdResultFields);
  readonly households: Household[];
  readonly findings: ReceiptFinding[];
}

/** Groups donors so a family or a shared email receives one statement. */
export const HouseholdResolver: {
  resolve(donors: Donor[], options: HouseholdOptions): HouseholdResult;
};
