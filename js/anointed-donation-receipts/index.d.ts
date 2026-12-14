// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

export type GiftKindValue = "none" | "cash" | "check" | "card" | "ach" | "nonCash";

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
  readonly NonCash: "nonCash";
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

export type AcknowledgmentLevelValue = "none" | "recommended" | "required";

/**
 * How much a gift needs a written acknowledgment. "none" is the undetermined value and the policy never returns it.
 */
export const AcknowledgmentLevel: {
  readonly None: "none";
  readonly Recommended: "recommended";
  readonly Required: "required";
};

export type ReceiptPathValue = "none" | "standard" | "quidProQuo" | "nonCash";

/** Which rule path produced a receipt. "none" is the undetermined value and the builder never returns it. */
export const ReceiptPath: {
  readonly None: "none";
  readonly Standard: "standard";
  readonly QuidProQuo: "quidProQuo";
  readonly NonCash: "nonCash";
};

export type HouseholdJoinReasonValue =
  | "none"
  | "primary"
  | "householdId"
  | "sharedEmail"
  | "addressAndFamilyName";

/** Why a donor belongs to a household. "none" is the undetermined value and a member never reports it. */
export const HouseholdJoinReason: {
  readonly None: "none";
  readonly Primary: "primary";
  readonly HouseholdId: "householdId";
  readonly SharedEmail: "sharedEmail";
  readonly AddressAndFamilyName: "addressAndFamilyName";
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

/** The person or household a gift is acknowledged to. Throws a TypeError unless id and displayName are set. */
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

/** True when the gift kind is cash, check, card or ach. */
export function isCashType(kind: string): boolean;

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
  toJSON(): { code: string; severity: ReceiptSeverityValue; message: string; subjectId?: string | null };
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

/** True when the value is a YYYY-MM-DD string naming a real calendar date. */
export function isCalendarDate(value: unknown): boolean;

/** The calendar year of a YYYY-MM-DD date. */
export function yearOf(date: string): number;

/** Adds whole days to a YYYY-MM-DD date with UTC arithmetic. */
export function addDays(date: string, days: number): string;

/** Formats integer minor units as US dollars, for example $1,234.56. */
export function usd(minor: number): string;

/** The formatting helpers, as one object. */
export const MoneyFormat: {
  usd(minor: number): string;
};

/** Serializes a receipt, a statement or a list of statements as the indented JSON text the .NET package writes. */
export function toJsonText(value: unknown): string;

/** The IRS dollar thresholds in integer minor units. */
export const IrsRules: {
  readonly acknowledgmentThresholdMinor: number;
  readonly quidProQuoThresholdMinor: number;
};

export interface StatementTextsFields {
  noGoodsOrServices: string;
  intangibleReligiousBenefits: string;
  goodsOrServicesProvided: string;
  quidProQuo: string;
}

/** The statement texts a receipt can carry. The library hides no default. */
export class StatementTexts {
  constructor(fields: StatementTextsFields);
  /** The default table, quoted from IRS Publication 1771. */
  static readonly pub1771: StatementTexts;
  readonly noGoodsOrServices: string;
  readonly intangibleReligiousBenefits: string;
  readonly goodsOrServicesProvided: string;
  readonly quidProQuo: string;
}

/** The outcome of the quid pro quo rules for one cash gift. */
export class QuidProQuoResult {
  readonly disclosureRequired: boolean;
  readonly paymentMinor: number;
  readonly benefitValueMinor: number;
  readonly deductibleMinor: number;
  readonly statement: string | null;
  readonly findings: ReceiptFinding[];
  toJSON(): {
    disclosureRequired: boolean;
    paymentMinor: number;
    benefitValueMinor: number;
    deductibleMinor: number;
    statement: string | null;
    findings: ReceiptFinding[];
  };
}

/** Decides whether one gift needs a written acknowledgment. */
export const AcknowledgmentPolicy: {
  for(gift: Gift): AcknowledgmentLevelValue;
};

/** The $75 quid pro quo disclosure and the deductible split. */
export const QuidProQuo: {
  evaluate(gift: Gift, texts: StatementTexts, organizationIsReligious: boolean): QuidProQuoResult;
};

export interface InsubstantialPolicyFields {
  lowCostArticleMaxMinor: number;
  maxBenefitMinor: number;
  maxPercentOfPaymentBasisPoints: number;
}

/** The caller's test for a benefit of insubstantial value, with the limits of one tax year. */
export class InsubstantialPolicy {
  constructor(fields: InsubstantialPolicyFields);
  readonly lowCostArticleMaxMinor: number;
  readonly maxBenefitMinor: number;
  readonly maxPercentOfPaymentBasisPoints: number;
  isInsubstantial(paymentMinor: number, benefitValueMinor: number): boolean;
}

/** What the shared receipt rules decided for one gift. */
export class ReceiptRuleResult {
  readonly path: ReceiptPathValue;
  readonly acknowledgment: AcknowledgmentLevelValue;
  readonly statement: string;
  readonly nonCashDescription: string | null;
}

/** Judges one gift against IRS Publication 1771 and Publication 526. */
export function evaluateReceiptRules(
  organization: Organization,
  gift: Gift,
  texts: StatementTexts,
): ReceiptRuleResult;

export interface ReceiptOptionsFields {
  texts: StatementTexts;
  clock: { today(): string };
  numbering: { next(): string };
  donorFilingDeadline?: string | null;
}

/** Everything the receipt builder needs from the caller. */
export class ReceiptOptions {
  constructor(fields: ReceiptOptionsFields);
  readonly texts: StatementTexts;
  readonly clock: { today(): string };
  readonly numbering: { next(): string };
  readonly donorFilingDeadline: string | null;
}

/** The written acknowledgment of one gift as data. */
export class Receipt {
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
  readonly findings: ReceiptFinding[];
  toJSON(): object;
  toJson(): string;
}

/** Assigns the next receipt number: the prefix and the number padded to six digits. */
export class InMemoryReceiptNumbering {
  constructor(fields: { prefix: string; start: number });
  next(): string;
}

/** Turns one gift into the written acknowledgment a donor keeps. */
export const ReceiptBuilder: {
  build(organization: Organization, donor: Donor, gift: Gift, options: ReceiptOptions): Receipt;
};

export interface HouseholdOptionsFields {
  groupByAddress: boolean;
  mergeBySharedEmail: boolean;
  stripPlusTag: boolean;
  doNotMerge: Array<[string, string]>;
}

/** The rules the household resolver applies. */
export class HouseholdOptions {
  constructor(fields: HouseholdOptionsFields);
  readonly groupByAddress: boolean;
  readonly mergeBySharedEmail: boolean;
  readonly stripPlusTag: boolean;
  readonly doNotMerge: Array<[string, string]>;
}

/** One donor in a household together with the reason the resolver joined it. */
export class HouseholdMember {
  constructor(fields: { donor: Donor; reason: HouseholdJoinReasonValue });
  readonly donor: Donor;
  readonly reason: HouseholdJoinReasonValue;
}

/** Donors the resolver treats as one statement recipient. */
export class Household {
  constructor(fields: { id: string; primary: Donor; members: HouseholdMember[] });
  readonly id: string;
  readonly primary: Donor;
  readonly members: HouseholdMember[];
}

/** What the resolver found. */
export class HouseholdResult {
  constructor(fields: { households: Household[]; findings: ReceiptFinding[] });
  readonly households: Household[];
  readonly findings: ReceiptFinding[];
}

/** Groups donors so a family or a shared email receives one statement. */
export const HouseholdResolver: {
  resolve(donors: Donor[], options: HouseholdOptions): HouseholdResult;
};

export interface StatementOptionsFields {
  texts: StatementTexts;
  clock: { today(): string };
  numbering: { next(): string };
  households: HouseholdOptions;
  donorFilingDeadline?: string | null;
}

/** Everything the statement builder needs from the caller. */
export class StatementOptions {
  constructor(fields: StatementOptionsFields);
  readonly texts: StatementTexts;
  readonly clock: { today(): string };
  readonly numbering: { next(): string };
  readonly households: HouseholdOptions;
  readonly donorFilingDeadline: string | null;
}

/** One gift on a year-end giving statement. */
export class StatementLine {
  readonly receiptNumber: string;
  readonly donorId: string;
  readonly giftId: string;
  readonly giftDate: string;
  readonly kind: GiftKindValue;
  readonly amountMinor: number | null;
  readonly nonCashDescription: string | null;
  readonly deductibleMinor: number | null;
  readonly acknowledgment: AcknowledgmentLevelValue;
  readonly path: ReceiptPathValue;
  readonly statement: string;
  toJSON(): object;
}

/** One household's giving for one calendar year as data. */
export class YearEndStatement {
  readonly householdId: string;
  readonly year: number;
  readonly issuedOn: string;
  readonly organizationName: string;
  readonly organizationEin: string;
  readonly signerName: string | null;
  readonly signerTitle: string | null;
  readonly primaryDonorId: string;
  readonly donorNames: string[];
  readonly lines: StatementLine[];
  readonly cashTotalMinor: number;
  readonly deductibleTotalMinor: number;
  readonly nonCashCount: number;
  readonly excludedGiftCount: number;
  readonly findings: ReceiptFinding[];
  toJSON(): object;
  toJson(): string;
}

/** Builds one year-end giving statement per household. */
export const StatementBuilder: {
  build(
    organization: Organization,
    donors: Donor[],
    gifts: Gift[],
    year: number,
    options: StatementOptions,
  ): YearEndStatement[];
};

/** Encodes text for HTML the way System.Net.WebUtility.HtmlEncode does. */
export function htmlEncode(text: string): string;

/** The #924 name for htmlEncode, kept so an existing consumer does not change. */
export const escapeHtml: typeof htmlEncode;

/** Encodes an already rendered HTML document as UTF-8 bytes, unchanged. */
export class PassThroughHtmlRenderer {
  render(html: string): Uint8Array;
}

/** The head, organization header and footer every HTML document is built from. */
export class TemplateSections {
  head(title: string): string[];
  organizationHeader(organizationName: string, organizationEin: string): string[];
  footer(issuedOn: string): string[];
}

/** Replaces {name} tokens in a statement text with the values the caller supplies. */
export class TokenReplacer {
  constructor(tokens: Record<string, string>);
  readonly tokens: Readonly<Record<string, string>>;
  replace(text: string): string;
}

/** Renders one receipt as HTML and plain text. */
export class ReceiptTemplate {
  renderHtml(receipt: Receipt): string;
  renderText(receipt: Receipt): string;
}

/** Renders one year-end statement as HTML and plain text. */
export class StatementTemplate {
  renderHtml(statement: YearEndStatement): string;
  renderText(statement: YearEndStatement): string;
}
