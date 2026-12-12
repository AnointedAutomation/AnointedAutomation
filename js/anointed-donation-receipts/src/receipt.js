// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { GiftKind, ReceiptFinding, ReceiptSeverity } from "./models.js";
import { usd } from "./money.js";
import { ReceiptPath, acknowledgmentFor, quidProQuoFor } from "./rules.js";

/**
 * A receipt numbering that keeps its counter in memory: the prefix followed by the number padded to six digits, for
 * example "R-000001", matching AnointedAutomation.DonationReceipts.Receipts.InMemoryReceiptNumbering.
 */
export class InMemoryReceiptNumbering {
  #prefix;
  #next;

  /**
   * @param {{ prefix: string, start: number }} fields
   */
  constructor(fields) {
    if (typeof fields.prefix !== "string") {
      throw new TypeError("InMemoryReceiptNumbering prefix is required.");
    }
    if (!Number.isSafeInteger(fields.start) || fields.start < 0) {
      throw new TypeError("The first receipt number must not be negative.");
    }
    this.#prefix = fields.prefix;
    this.#next = fields.start;
  }

  /**
   * @returns {string} The next receipt number, then advances the counter by one.
   */
  next() {
    const number = this.#next;
    this.#next += 1;
    return `${this.#prefix}${String(number).padStart(6, "0")}`;
  }
}

/**
 * The written acknowledgment of one gift as data, matching AnointedAutomation.DonationReceipts.Receipt. It carries no
 * HTML; a template renders it.
 */
export class Receipt {
  #findings;

  /**
   * @param {{
   *   receiptNumber: string,
   *   issuedOn: string,
   *   organizationName: string,
   *   organizationEin: string,
   *   donorId: string,
   *   donorName: string,
   *   giftId: string,
   *   giftDate: string,
   *   amountMinor: number | null,
   *   nonCashDescription: string | null,
   *   acknowledgment: string,
   *   path: string,
   *   statement: string,
   *   quidProQuoResult: import("./rules.js").QuidProQuoResult | null,
   *   findings: ReceiptFinding[],
   * }} fields
   */
  constructor(fields) {
    this.receiptNumber = fields.receiptNumber;
    this.issuedOn = fields.issuedOn;
    this.organizationName = fields.organizationName;
    this.organizationEin = fields.organizationEin;
    this.donorId = fields.donorId;
    this.donorName = fields.donorName;
    this.giftId = fields.giftId;
    this.giftDate = fields.giftDate;
    this.amountMinor = fields.amountMinor;
    this.nonCashDescription = fields.nonCashDescription;
    this.acknowledgment = fields.acknowledgment;
    this.path = fields.path;
    this.statement = fields.statement;
    this.quidProQuoResult = fields.quidProQuoResult;
    this.#findings = fields.findings.slice();
  }

  /**
   * @returns {ReceiptFinding[]} The findings the rules produced, ordered by code.
   */
  get findings() {
    return this.#findings.slice();
  }

  /**
   * The same JSON AnointedAutomation.DonationReceipts.Receipt.ToJson writes: camelCase names in declaration order, two
   * space indentation, a line feed, enum values as camelCase strings and dates as YYYY-MM-DD.
   *
   * @returns {string} The JSON text. The same receipt always produces the same bytes.
   */
  toJson() {
    const quidProQuo = this.quidProQuoResult === null || this.quidProQuoResult === undefined
      ? null
      : {
        paymentMinor: this.quidProQuoResult.paymentMinor,
        benefitValueMinor: this.quidProQuoResult.benefitValueMinor,
        deductibleMinor: this.quidProQuoResult.deductibleMinor,
        disclosure: this.quidProQuoResult.disclosure,
      };
    return JSON.stringify({
      receiptNumber: this.receiptNumber,
      issuedOn: this.issuedOn,
      organizationName: this.organizationName,
      organizationEin: this.organizationEin,
      donorId: this.donorId,
      donorName: this.donorName,
      giftId: this.giftId,
      giftDate: this.giftDate,
      amountMinor: this.amountMinor,
      nonCashDescription: this.nonCashDescription,
      acknowledgment: this.acknowledgment,
      path: this.path,
      statement: this.statement,
      quidProQuoResult: quidProQuo,
      findings: this.#findings.map((finding) => ({
        code: finding.code,
        severity: finding.severity,
        message: finding.message,
        subjectId: finding.subjectId === undefined ? null : finding.subjectId,
      })),
    }, null, 2);
  }
}

/**
 * Turns one gift into the written acknowledgment a donor keeps, matching
 * AnointedAutomation.DonationReceipts.Receipts.ReceiptBuilder.
 */
export const ReceiptBuilder = Object.freeze({
  /**
   * @param {import("./models.js").Organization} organization The charity issuing the acknowledgment.
   * @param {import("./models.js").Donor} donor The donor the gift belongs to.
   * @param {import("./models.js").Gift} gift The gift to acknowledge.
   * @param {{ texts: import("./rules.js").StatementTexts, clock: { today: () => string }, numbering: { next: () => string }, donorFilingDeadline?: string | null }} options
   * @returns {Receipt} The acknowledgment as data.
   */
  build(organization, donor, gift, options) {
    for (const [name, value] of [["organization", organization], ["donor", donor], ["gift", gift], ["options", options]]) {
      if (value === null || value === undefined) {
        throw new TypeError(`ReceiptBuilder ${name} is required.`);
      }
    }
    if (gift.donorId !== donor.id) {
      throw new TypeError(`Gift ${gift.id} belongs to donor ${gift.donorId}, not ${donor.id}.`);
    }
    // IRS Publication 1771: the thresholds are US dollar amounts, so a gift in any other currency is rejected.
    if (gift.currency !== "USD") {
      throw new TypeError(`Gift ${gift.id} currency ${gift.currency} is not USD; IRS receipt rules apply to USD only.`);
    }

    const reportableBenefits = reportableBenefitsFor(organization, gift);
    const path = pathFor(gift, reportableBenefits);
    const statement = statementFor(organization, gift, reportableBenefits, options.texts);
    const issuedOn = options.clock.today();

    const findings = [];
    if (typeof statement !== "string" || statement.trim() === "") {
      findings.push(new ReceiptFinding({
        code: "receipt.missing-statement",
        severity: ReceiptSeverity.Error,
        message: `Receipt for gift ${gift.id} has no goods or services statement.`,
        subjectId: gift.id,
      }));
    }
    const deadline = options.donorFilingDeadline === undefined ? null : options.donorFilingDeadline;
    if (deadline !== null && issuedOn > deadline) {
      // The acknowledgment is contemporaneous only if the donor has it in time; the caller supplies that date.
      findings.push(new ReceiptFinding({
        code: "receipt.timing",
        severity: ReceiptSeverity.Warning,
        message: `Receipt for gift ${gift.id} was issued on ${issuedOn}, after the donor's likely filing deadline of ${deadline}.`,
        subjectId: gift.id,
      }));
    }
    findings.sort((left, right) => (left.code < right.code ? -1 : left.code > right.code ? 1 : 0));

    const nonCashDescription = gift.kind === GiftKind.NonCash
      ? `${categoryName(gift.nonCashCategory)}: ${gift.description}`
      : null;
    const quidProQuoResult = path === ReceiptPath.QuidProQuo
      ? quidProQuoFor(gift, reportableBenefits, options.texts)
      : null;

    return new Receipt({
      receiptNumber: options.numbering.next(),
      issuedOn,
      organizationName: organization.legalName,
      organizationEin: organization.ein,
      donorId: donor.id,
      donorName: donor.displayName,
      giftId: gift.id,
      giftDate: gift.date,
      amountMinor: gift.kind === GiftKind.NonCash ? null : gift.amountMinor,
      nonCashDescription,
      acknowledgment: acknowledgmentFor(gift),
      path,
      statement,
      quidProQuoResult,
      findings,
    });
  },
});

/**
 * The display name of a non-cash category, spelled as the .NET enum member so both stacks print "Property: A piano".
 *
 * @param {string} value The category value, such as "property".
 * @returns {string} The display name, such as "Property".
 */
function categoryName(value) {
  const names = { vehicle: "Vehicle", securities: "Securities", property: "Property", other: "Other" };
  const name = names[value];
  if (name === undefined) {
    throw new TypeError(`Unknown non-cash category ${value}.`);
  }
  return name;
}

/**
 * The benefits that count as goods or services: substantial, and at a religious organization not an intangible
 * religious benefit, which IRS Publication 1771 does not treat as goods or services.
 *
 * @param {import("./models.js").Organization} organization
 * @param {import("./models.js").Gift} gift
 * @returns {import("./models.js").GiftBenefit[]}
 */
function reportableBenefitsFor(organization, gift) {
  return gift.benefits.filter((benefit) => {
    if (benefit.isInsubstantial) {
      return false;
    }
    return !(organization.isReligiousOrg && benefit.isIntangibleReligious);
  });
}

/**
 * @param {import("./models.js").Gift} gift
 * @param {import("./models.js").GiftBenefit[]} reportableBenefits
 * @returns {string}
 */
function pathFor(gift, reportableBenefits) {
  if (gift.kind === GiftKind.NonCash) {
    return ReceiptPath.NonCash;
  }
  return reportableBenefits.length > 0 ? ReceiptPath.QuidProQuo : ReceiptPath.Standard;
}

/**
 * Chooses and fills the one statement the receipt carries.
 *
 * @param {import("./models.js").Organization} organization
 * @param {import("./models.js").Gift} gift
 * @param {import("./models.js").GiftBenefit[]} reportableBenefits
 * @param {import("./rules.js").StatementTexts} texts
 * @returns {string}
 */
function statementFor(organization, gift, reportableBenefits, texts) {
  if (reportableBenefits.length > 0) {
    let valueMinor = 0;
    const descriptions = [];
    for (const benefit of reportableBenefits) {
      const hasValue = benefit.fairMarketValueMinor !== null && benefit.fairMarketValueMinor !== undefined;
      if (!hasValue) {
        throw new TypeError(`Gift ${gift.id} benefit '${benefit.description}' needs fairMarketValueMinor.`);
      }
      descriptions.push(benefit.description);
      valueMinor += benefit.fairMarketValueMinor;
    }
    return texts.goodsOrServicesProvided
      .replaceAll("{description}", descriptions.join(", "))
      .replaceAll("{value}", usd(valueMinor));
  }

  if (organization.isReligiousOrg && gift.benefits.length > 0
    && gift.benefits.every((benefit) => benefit.isIntangibleReligious)) {
    return texts.intangibleReligiousBenefits;
  }

  return texts.noGoodsOrServices;
}
