// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { ReceiptFinding, ReceiptSeverity } from "./models.js";

/**
 * One gift on a year-end statement: the receipt number it was acknowledged with, its calendar date, its cash amount or
 * its property description, and the goods-or-services statement that gift carries.
 */
export class YearEndLine {
  /**
   * @param {{ receiptNumber: string, giftDate: string, amountMinor: number | null, nonCashDescription: string | null, statement: string }} fields
   */
  constructor(fields) {
    if (typeof fields.receiptNumber !== "string" || fields.receiptNumber.trim() === "") {
      throw new TypeError("A statement line needs a receipt number.");
    }
    if (typeof fields.statement !== "string" || fields.statement.trim() === "") {
      throw new TypeError("A statement line needs the goods or services statement.");
    }
    this.receiptNumber = fields.receiptNumber;
    this.giftDate = fields.giftDate;
    this.amountMinor = fields.amountMinor;
    this.nonCashDescription = fields.nonCashDescription;
    this.statement = fields.statement;
  }
}

/**
 * A year-end statement for one donor and one calendar year, matching
 * AnointedAutomation.DonationReceipts.YearEndStatement.
 */
export class YearEndStatement {
  #lines;
  #findings;

  /**
   * @param {{
   *   year: number,
   *   organizationName: string,
   *   organizationEin: string,
   *   donorId: string,
   *   donorName: string,
   *   lines: YearEndLine[],
   *   totalCashMinor: number,
   *   nonCashGiftCount: number,
   *   statement: string,
   *   findings: ReceiptFinding[],
   * }} fields
   */
  constructor(fields) {
    this.year = fields.year;
    this.organizationName = fields.organizationName;
    this.organizationEin = fields.organizationEin;
    this.donorId = fields.donorId;
    this.donorName = fields.donorName;
    this.#lines = fields.lines.slice();
    this.totalCashMinor = fields.totalCashMinor;
    this.nonCashGiftCount = fields.nonCashGiftCount;
    this.statement = fields.statement;
    this.#findings = fields.findings.slice();
  }

  /**
   * @returns {YearEndLine[]} The gifts in the year, ordered by gift date and then receipt number.
   */
  get lines() {
    return this.#lines.slice();
  }

  /**
   * @returns {ReceiptFinding[]} The findings, ordered by code and subject.
   */
  get findings() {
    return this.#findings.slice();
  }

  /**
   * The same JSON AnointedAutomation.DonationReceipts.YearEndStatement.ToJson writes.
   *
   * @returns {string} The JSON text.
   */
  toJson() {
    return JSON.stringify({
      year: this.year,
      organizationName: this.organizationName,
      organizationEin: this.organizationEin,
      donorId: this.donorId,
      donorName: this.donorName,
      lines: this.#lines.map((line) => ({
        receiptNumber: line.receiptNumber,
        giftDate: line.giftDate,
        amountMinor: line.amountMinor,
        nonCashDescription: line.nonCashDescription,
        statement: line.statement,
      })),
      totalCashMinor: this.totalCashMinor,
      nonCashGiftCount: this.nonCashGiftCount,
      statement: this.statement,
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
 * Builds the year-end statement for one donor and one calendar year from the receipts already issued, matching
 * AnointedAutomation.DonationReceipts.Statements.YearEndStatementBuilder.
 */
export const YearEndStatementBuilder = Object.freeze({
  /**
   * @param {import("./models.js").Organization} organization The charity issuing the statement.
   * @param {import("./models.js").Donor} donor The donor the statement belongs to.
   * @param {import("./receipt.js").Receipt[]} receipts The receipts issued to that donor, any years included.
   * @param {number} year The calendar year to summarize, 1900 to 9999.
   * @returns {YearEndStatement} The statement as data.
   */
  build(organization, donor, receipts, year) {
    for (const [name, value] of [["organization", organization], ["donor", donor], ["receipts", receipts]]) {
      if (value === null || value === undefined) {
        throw new TypeError(`YearEndStatementBuilder ${name} is required.`);
      }
    }
    if (!Number.isSafeInteger(year) || year < 1900 || year > 9999) {
      throw new RangeError("A statement year must be between 1900 and 9999.");
    }

    const lines = [];
    const findings = [];
    const seenNumbers = new Set();
    let totalCashMinor = 0;
    let nonCashGiftCount = 0;

    for (const receipt of receipts) {
      if (receipt === null || receipt === undefined) {
        throw new TypeError("A receipt must not be null.");
      }
      if (receipt.donorId !== donor.id) {
        throw new TypeError(`Receipt ${receipt.receiptNumber} belongs to donor ${receipt.donorId}, not ${donor.id}.`);
      }
      if (Number(receipt.giftDate.slice(0, 4)) !== year) {
        // A gift in another year belongs to that year's statement, so it is reported rather than counted.
        findings.push(new ReceiptFinding({
          code: "statement.gift-outside-year",
          severity: ReceiptSeverity.Info,
          message: `Receipt ${receipt.receiptNumber} is dated ${receipt.giftDate} and is not part of the ${year} statement.`,
          subjectId: receipt.giftId,
        }));
        continue;
      }
      if (seenNumbers.has(receipt.receiptNumber)) {
        findings.push(new ReceiptFinding({
          code: "statement.duplicate-receipt",
          severity: ReceiptSeverity.Error,
          message: `Receipt number ${receipt.receiptNumber} appears more than once in the ${year} statement.`,
          subjectId: receipt.giftId,
        }));
      }
      seenNumbers.add(receipt.receiptNumber);

      lines.push(new YearEndLine({
        receiptNumber: receipt.receiptNumber,
        giftDate: receipt.giftDate,
        amountMinor: receipt.amountMinor,
        nonCashDescription: receipt.nonCashDescription,
        statement: receipt.statement,
      }));
      if (receipt.amountMinor === null || receipt.amountMinor === undefined) {
        nonCashGiftCount += 1;
      } else {
        totalCashMinor += receipt.amountMinor;
      }
    }

    if (lines.length === 0) {
      throw new TypeError(`Donor ${donor.id} has no receipt in ${year}, so there is no statement to build.`);
    }

    lines.sort((left, right) => {
      if (left.giftDate !== right.giftDate) {
        return left.giftDate < right.giftDate ? -1 : 1;
      }
      return left.receiptNumber < right.receiptNumber ? -1 : left.receiptNumber > right.receiptNumber ? 1 : 0;
    });
    findings.sort((left, right) => {
      if (left.code !== right.code) {
        return left.code < right.code ? -1 : 1;
      }
      const leftSubject = left.subjectId === undefined || left.subjectId === null ? "" : left.subjectId;
      const rightSubject = right.subjectId === undefined || right.subjectId === null ? "" : right.subjectId;
      if (leftSubject !== rightSubject) {
        return leftSubject < rightSubject ? -1 : 1;
      }
      return left.message < right.message ? -1 : left.message > right.message ? 1 : 0;
    });

    return new YearEndStatement({
      year,
      organizationName: organization.legalName,
      organizationEin: organization.ein,
      donorId: donor.id,
      donorName: donor.displayName,
      lines,
      totalCashMinor,
      nonCashGiftCount,
      statement: `This statement lists the gifts ${donor.displayName} made to ${organization.legalName} during ${year}. Each line states what, if anything, was provided in exchange for that gift.`,
      findings,
    });
  },
});
