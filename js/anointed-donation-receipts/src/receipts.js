// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { toJsonText } from "./json.js";
import { GiftKind, ReceiptFinding } from "./models.js";
import {
  AcknowledgmentPolicy,
  QuidProQuo,
  ReceiptPath,
  StatementTexts,
  evaluateReceiptRules,
} from "./rules.js";

/**
 * Everything the receipt builder needs from the caller: the statement wording, the clock that supplies the issue
 * date, the receipt numbering and the optional date the donor is likely to file by. Nothing here has a hidden default.
 */
export class ReceiptOptions {
  /**
   * @param {{
   *   texts: StatementTexts,
   *   clock: { today(): string },
   *   numbering: { next(): string },
   *   donorFilingDeadline?: string | null,
   * }} fields The options.
   * @throws {TypeError} A required option is missing.
   */
  constructor(fields) {
    if (!(fields.texts instanceof StatementTexts)) {
      throw new TypeError("Receipt options need statement texts.");
    }
    if (fields.clock === null || typeof fields.clock !== "object" || typeof fields.clock.today !== "function") {
      throw new TypeError("Receipt options need a clock with today().");
    }
    if (fields.numbering === null || typeof fields.numbering !== "object" || typeof fields.numbering.next !== "function") {
      throw new TypeError("Receipt options need a numbering with next().");
    }

    this.texts = fields.texts;
    this.clock = fields.clock;
    this.numbering = fields.numbering;
    this.donorFilingDeadline = fields.donorFilingDeadline ?? null;
    Object.freeze(this);
  }
}

/**
 * The written acknowledgment of one gift as data: who issued it, to whom, for which gift, at which acknowledgment
 * level, with the exact goods-or-services statement and the findings the rules produced. It carries no HTML; a
 * template renders it.
 */
export class Receipt {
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
   *   findings: import("./models.js").ReceiptFinding[],
   * }} fields The acknowledgment.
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
    this.findings = Object.freeze([...fields.findings]);
    Object.freeze(this);
  }

  /** @returns {object} The receipt in the member order the .NET serializer writes. */
  toJSON() {
    return {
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
      quidProQuoResult: this.quidProQuoResult,
      findings: this.findings,
    };
  }

  /**
   * Serializes the receipt as indented camelCase JSON, with dates as YYYY-MM-DD and no trailing newline.
   *
   * @returns {string} The JSON text. The same receipt always produces the same bytes.
   */
  toJson() {
    return toJsonText(this);
  }
}

/**
 * Assigns the next receipt number. The kit never generates an id itself, so a caller can keep its own sequence and
 * make it gap-free or per-year as it needs.
 */
export class InMemoryReceiptNumbering {
  #prefix;

  #next;

  /**
   * @param {{ prefix: string, start: number }} fields The text before the number and the first number to hand out.
   * @throws {TypeError} The prefix or the first number is missing.
   * @throws {RangeError} The first number is negative.
   */
  constructor(fields) {
    if (typeof fields.prefix !== "string") {
      throw new TypeError("The receipt number prefix is required.");
    }
    if (!Number.isSafeInteger(fields.start)) {
      throw new TypeError("The first receipt number is required, as an integer; the kit never assumes a start.");
    }
    if (fields.start < 0) {
      throw new RangeError("The first receipt number must not be negative.");
    }

    this.#prefix = fields.prefix;
    this.#next = fields.start;
    Object.freeze(this);
  }

  /**
   * The next receipt number, then advances the counter by one: the prefix and the number padded to six digits.
   *
   * @returns {string} The number to print on the next acknowledgment, for example `R-000001`.
   */
  next() {
    const number = this.#next;
    this.#next += 1;
    return `${this.#prefix}${String(number).padStart(6, "0")}`;
  }
}

/**
 * Turns one gift into the written acknowledgment a donor keeps. The builder decides the acknowledgment level, the
 * rule path and the exact goods-or-services statement through the shared receipt rules, and reports what is wrong as
 * typed findings instead of throwing for a normal audit outcome.
 */
export const ReceiptBuilder = Object.freeze({
  /**
   * Builds the acknowledgment for one gift.
   *
   * @param {import("./models.js").Organization} organization The charity issuing the acknowledgment.
   * @param {import("./models.js").Donor} donor The donor the gift belongs to.
   * @param {import("./models.js").Gift} gift The gift to acknowledge.
   * @param {ReceiptOptions} options Statement texts, clock, numbering and the optional filing deadline.
   * @returns {Receipt} The acknowledgment as data.
   * @throws {TypeError} The gift belongs to another donor, its currency is not USD, or a benefit needs a value it
   *   does not have.
   */
  build(organization, donor, gift, options) {
    validateBuildArguments(donor, gift, options);

    const rules = evaluateReceiptRules(organization, gift, options.texts);
    const quidProQuoResult = resolveQuidProQuo(organization, gift, options, rules.path);
    const statement = combineStatement(rules.statement, quidProQuoResult);
    const issuedOn = options.clock.today();
    const findings = collectFindings(gift, options, issuedOn, statement, quidProQuoResult);
    findings.sort(compareFindings);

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
      nonCashDescription: rules.nonCashDescription,
      acknowledgment: rules.acknowledgment,
      path: rules.path,
      statement,
      quidProQuoResult,
      findings,
    });
  },
});

/**
 * Throws unless the receipt options are present and the gift belongs to the donor and is in USD.
 *
 * @param {import("./models.js").Donor} donor The donor.
 * @param {import("./models.js").Gift} gift The gift.
 * @param {ReceiptOptions} options The receipt options.
 */
function validateBuildArguments(donor, gift, options) {
  if (!(options instanceof ReceiptOptions)) {
    throw new TypeError("ReceiptBuilder.build needs receipt options.");
  }
  if (gift.donorId !== donor.id) {
    throw new TypeError(`Gift ${gift.id} belongs to donor ${gift.donorId}, not ${donor.id}.`);
  }
  if (gift.currency !== "USD") {
    throw new TypeError(`Gift ${gift.id} currency ${gift.currency} is not USD; IRS receipt rules apply to USD only.`);
  }
}

/**
 * Evaluates the quid pro quo rules when the gift took the quid pro quo path.
 *
 * @param {import("./models.js").Organization} organization The charity issuing the acknowledgment.
 * @param {import("./models.js").Gift} gift The gift.
 * @param {ReceiptOptions} options The receipt options.
 * @param {string} path The rule path.
 * @returns {import("./rules.js").QuidProQuoResult | null} The result, or null when the path is not quid pro quo.
 */
function resolveQuidProQuo(organization, gift, options, path) {
  if (path !== ReceiptPath.QuidProQuo) {
    return null;
  }
  return QuidProQuo.evaluate(gift, options.texts, organization.isReligiousOrg);
}

/**
 * Appends the quid pro quo disclosure sentence to the base statement when one is required.
 *
 * @param {string} baseStatement The statement the rules chose.
 * @param {import("./rules.js").QuidProQuoResult | null} quidProQuoResult The quid pro quo result.
 * @returns {string} The statement the receipt carries.
 */
function combineStatement(baseStatement, quidProQuoResult) {
  if (quidProQuoResult === null) {
    return baseStatement;
  }
  if (!quidProQuoResult.disclosureRequired || quidProQuoResult.statement === null) {
    return baseStatement;
  }
  return `${baseStatement} ${quidProQuoResult.statement}`;
}

/**
 * Collects the quid pro quo, missing-statement and late-timing findings for one receipt.
 *
 * @param {import("./models.js").Gift} gift The gift.
 * @param {ReceiptOptions} options The receipt options.
 * @param {string} issuedOn The issue date.
 * @param {string} statement The final statement.
 * @param {import("./rules.js").QuidProQuoResult | null} quidProQuoResult The quid pro quo result.
 * @returns {import("./models.js").ReceiptFinding[]} The findings, unsorted.
 */
function collectFindings(gift, options, issuedOn, statement, quidProQuoResult) {
  const findings = [];
  if (quidProQuoResult !== null) {
    findings.push(...quidProQuoResult.findings);
  }

  if (statement.trim() === "") {
    findings.push(new ReceiptFinding({
      code: "receipt.missing-statement",
      severity: "error",
      message: `Receipt for gift ${gift.id} has no goods or services statement.`,
      subjectId: gift.id,
    }));
  }

  const deadline = options.donorFilingDeadline;
  if (deadline !== null && deadline !== undefined && issuedOn > deadline) {
    findings.push(new ReceiptFinding({
      code: "receipt.timing",
      severity: "warning",
      message: `Receipt for gift ${gift.id} was issued on ${issuedOn}, after the donor's likely filing deadline of ${deadline}.`,
      subjectId: gift.id,
    }));
  }

  return findings;
}

/**
 * Orders findings by code, then subject, then message, so the same inputs always produce the same list.
 *
 * @param {import("./models.js").ReceiptFinding} left The first finding.
 * @param {import("./models.js").ReceiptFinding} right The second finding.
 * @returns {number} A negative, zero or positive number.
 */
function compareFindings(left, right) {
  if (left.code !== right.code) {
    return left.code < right.code ? -1 : 1;
  }
  const leftSubject = left.subjectId ?? "";
  const rightSubject = right.subjectId ?? "";
  if (leftSubject !== rightSubject) {
    return leftSubject < rightSubject ? -1 : 1;
  }
  if (left.message !== right.message) {
    return left.message < right.message ? -1 : 1;
  }
  return 0;
}
