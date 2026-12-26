// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { yearOf } from "./dates.js";
import { HouseholdOptions, HouseholdResolver } from "./households.js";
import { toJsonText } from "./json.js";
import { GiftKind, ReceiptFinding } from "./models.js";
import { compareFindings, ordinal } from "./ordering.js";
import {
  AcknowledgmentLevel,
  QuidProQuo,
  StatementTexts,
  evaluateReceiptRules,
} from "./rules.js";

/**
 * Everything the statement builder needs from the caller: the statement wording, the clock that supplies the issue
 * date, the receipt numbering that numbers each line, the household grouping and the optional date the donor is likely
 * to file by. Nothing here has a hidden default.
 */
export class StatementOptions {
  /**
   * @param {{
   *   texts: StatementTexts,
   *   clock: { today(): string },
   *   numbering: { next(): string },
   *   households: HouseholdOptions,
   *   donorFilingDeadline?: string | null,
   * }} fields The options.
   * @throws {TypeError} A required option is missing.
   */
  constructor(fields) {
    if (!(fields.texts instanceof StatementTexts)) {
      throw new TypeError("Statement options need statement texts.");
    }
    if (fields.clock === null || typeof fields.clock !== "object" || typeof fields.clock.today !== "function") {
      throw new TypeError("Statement options need a clock with today().");
    }
    if (fields.numbering === null || typeof fields.numbering !== "object" || typeof fields.numbering.next !== "function") {
      throw new TypeError("Statement options need a numbering with next().");
    }
    if (!(fields.households instanceof HouseholdOptions)) {
      throw new TypeError("Statement options need household options.");
    }

    this.texts = fields.texts;
    this.clock = fields.clock;
    this.numbering = fields.numbering;
    this.households = fields.households;
    this.donorFilingDeadline = fields.donorFilingDeadline ?? null;
    Object.freeze(this);
  }
}

/**
 * One gift on a year-end giving statement: who gave it, when, how much, what the donor may deduct, which rule path
 * judged it, its receipt number and the exact goods-or-services statement the acknowledgment needs for that gift.
 */
export class StatementLine {
  /**
   * @param {{
   *   receiptNumber: string,
   *   donorId: string,
   *   giftId: string,
   *   giftDate: string,
   *   kind: string,
   *   amountMinor: number | null,
   *   nonCashDescription: string | null,
   *   deductibleMinor: number | null,
   *   acknowledgment: string,
   *   path: string,
   *   statement: string,
   * }} fields The line.
   */
  constructor(fields) {
    this.receiptNumber = fields.receiptNumber;
    this.donorId = fields.donorId;
    this.giftId = fields.giftId;
    this.giftDate = fields.giftDate;
    this.kind = fields.kind;
    this.amountMinor = fields.amountMinor;
    this.nonCashDescription = fields.nonCashDescription;
    this.deductibleMinor = fields.deductibleMinor;
    this.acknowledgment = fields.acknowledgment;
    this.path = fields.path;
    this.statement = fields.statement;
    Object.freeze(this);
  }

  /** @returns {object} The line in the member order the shared statement document writes. */
  toJSON() {
    return {
      receiptNumber: this.receiptNumber,
      giftId: this.giftId,
      donorId: this.donorId,
      giftDate: this.giftDate,
      amountMinor: this.amountMinor,
      nonCashDescription: this.nonCashDescription,
      acknowledgment: this.acknowledgment,
      path: this.path,
      statement: this.statement,
    };
  }
}

/**
 * One household's giving for one calendar year as data: the members and their totals, one line per gift with the
 * statement that gift needs, the combined cash and deductible totals and the findings the rules produced. IRS
 * Publication 1771 allows one acknowledgment to cover several gifts when it states what each gift needs, so this one
 * document serves a donor's year.
 */
export class YearEndStatement {
  /**
   * @param {{
   *   householdId: string,
   *   year: number,
   *   issuedOn: string,
   *   organizationName: string,
   *   organizationEin: string,
   *   signerName: string | null,
   *   signerTitle: string | null,
   *   primaryDonorId: string,
   *   donorNames: string[],
   *   lines: StatementLine[],
   *   cashTotalMinor: number,
   *   deductibleTotalMinor: number,
   *   nonCashCount: number,
   *   excludedGiftCount: number,
   *   findings: ReceiptFinding[],
   * }} fields The statement.
   * @throws {TypeError} The household id is missing, or the year is outside 1 to 9999.
   * @throws {RangeError} A count is negative.
   */
  constructor(fields) {
    if (typeof fields.householdId !== "string" || fields.householdId.trim() === "") {
      throw new TypeError("A year-end statement needs a household id.");
    }
    if (!Number.isInteger(fields.year) || fields.year < 1 || fields.year > 9999) {
      throw new TypeError("The year must be a four-digit calendar year.");
    }
    if (fields.nonCashCount < 0 || fields.excludedGiftCount < 0) {
      throw new RangeError("A count cannot be negative.");
    }

    this.householdId = fields.householdId;
    this.year = fields.year;
    this.issuedOn = fields.issuedOn;
    this.organizationName = fields.organizationName;
    this.organizationEin = fields.organizationEin;
    this.signerName = fields.signerName ?? null;
    this.signerTitle = fields.signerTitle ?? null;
    this.primaryDonorId = fields.primaryDonorId;
    this.donorNames = Object.freeze([...fields.donorNames]);
    this.lines = Object.freeze([...fields.lines]);
    this.cashTotalMinor = fields.cashTotalMinor;
    this.deductibleTotalMinor = fields.deductibleTotalMinor;
    this.nonCashCount = fields.nonCashCount;
    this.excludedGiftCount = fields.excludedGiftCount;
    this.findings = Object.freeze([...fields.findings]);
    Object.freeze(this);
  }

  /** @returns {object} The statement in the member order the shared statement document writes. */
  toJSON() {
    return {
      householdId: this.householdId,
      year: this.year,
      issuedOn: this.issuedOn,
      organizationName: this.organizationName,
      organizationEin: this.organizationEin,
      signerName: this.signerName,
      signerTitle: this.signerTitle,
      primaryDonorId: this.primaryDonorId,
      donorNames: this.donorNames,
      lines: this.lines,
      cashTotalMinor: this.cashTotalMinor,
      nonCashCount: this.nonCashCount,
      findings: this.findings,
    };
  }

  /**
   * Serializes the statement as indented camelCase JSON, with dates as YYYY-MM-DD and no trailing newline.
   *
   * @returns {string} The JSON text. The same statement always produces the same bytes.
   */
  toJson() {
    return toJsonText(this);
  }
}

/**
 * Builds one year-end giving statement per household: every gift of the calendar year in date then id order, the
 * exact statement each gift needs, a receipt number per line, a deductible total after any quid pro quo reduction and
 * the totals of each member. Everything is integer minor units and stable order.
 */
export const StatementBuilder = Object.freeze({
  /**
   * Builds the statements for one calendar year.
   *
   * @param {import("./models.js").Organization} organization The charity that received the gifts.
   * @param {import("./models.js").Donor[]} donors Every donor to group into households.
   * @param {import("./models.js").Gift[]} gifts Every gift to consider; a gift outside the year is left out and counted.
   * @param {number} year The calendar year the statements cover.
   * @param {StatementOptions} options Statement texts, clock, numbering, household rules and the deadline.
   * @returns {YearEndStatement[]} One statement per household, ordered by household id.
   * @throws {TypeError} An argument is bad, a donor id repeats, a gift names an unknown donor, or a household's gifts
   *   mix currencies or are not in US dollars.
   */
  build(organization, donors, gifts, year, options) {
    assertBuildInput(options, year);
    const donorById = indexDonors(donors);
    const donorList = [...donorById.values()];
    const giftsByDonor = indexGiftsByDonor(gifts, donorById);

    const households = HouseholdResolver.resolve(donorList, options.households);
    const issuedOn = options.clock.today();
    const statements = households.households.map((household) => buildOne(
      organization,
      household,
      giftsByDonor,
      year,
      issuedOn,
      options,
    ));

    statements.sort((left, right) => ordinal(left.householdId, right.householdId));
    return Object.freeze(statements);
  },
});

/**
 * Builds the statement of one household, numbering its lines in date then gift id order.
 *
 * @param {import("./models.js").Organization} organization The charity.
 * @param {import("./households.js").Household} household The household.
 * @param {Map<string, import("./models.js").Gift[]>} giftsByDonor The gifts of each donor.
 * @param {number} year The calendar year.
 * @param {string} issuedOn The issue date.
 * @param {StatementOptions} options The options.
 * @returns {YearEndStatement} The statement.
 */
function buildOne(organization, household, giftsByDonor, year, issuedOn, options) {
  const selection = selectHouseholdGifts(household, giftsByDonor, year);
  requireOneCurrency(household.id, selection.householdGifts);
  const lines = buildLines(household, selection.includedByMember, organization, options);
  const findings = statementFindings(household, year, selection.excludedGiftCount, lines, issuedOn, options.donorFilingDeadline);
  const totals = statementTotals(lines);

  return new YearEndStatement({
    householdId: household.id,
    year,
    issuedOn,
    organizationName: organization.legalName,
    organizationEin: organization.ein,
    signerName: organization.signerName,
    signerTitle: organization.signerTitle,
    primaryDonorId: household.primary.id,
    donorNames: household.members.map((member) => member.donor.displayName),
    lines,
    cashTotalMinor: totals.cashTotalMinor,
    deductibleTotalMinor: totals.deductibleTotalMinor,
    nonCashCount: totals.nonCashCount,
    excludedGiftCount: selection.excludedGiftCount,
    findings,
  });
}

/**
 * Validates statement build input.
 *
 * @param {StatementOptions} options The options.
 * @param {number} year The calendar year.
 * @throws {TypeError} When input is invalid.
 */
function assertBuildInput(options, year) {
  if (!(options instanceof StatementOptions)) {
    throw new TypeError("StatementBuilder.build needs statement options.");
  }
  if (!Number.isInteger(year) || year < 1 || year > 9999) {
    throw new TypeError("The year must be a four-digit calendar year.");
  }
}

/**
 * Indexes donors by id and preserves input order.
 *
 * @param {import("./models.js").Donor[]} donors The donors.
 * @returns {Map<string, import("./models.js").Donor>} Donors by id.
 * @throws {TypeError} When a donor is null or duplicated.
 */
function indexDonors(donors) {
  const donorById = new Map();
  for (const donor of donors) {
    if (donor === null || donor === undefined) {
      throw new TypeError("A donor must not be null.");
    }
    if (donorById.has(donor.id)) {
      throw new TypeError(`Donor id ${donor.id} appears more than once.`);
    }
    donorById.set(donor.id, donor);
  }
  return donorById;
}

/**
 * Groups gifts by donor id after validating donor references.
 *
 * @param {import("./models.js").Gift[]} gifts The gifts.
 * @param {Map<string, import("./models.js").Donor>} donorById Donors by id.
 * @returns {Map<string, import("./models.js").Gift[]>} Gifts grouped by donor id.
 * @throws {TypeError} When a gift is null or references an unknown donor.
 */
function indexGiftsByDonor(gifts, donorById) {
  const giftsByDonor = new Map();
  for (const gift of gifts) {
    if (gift === null || gift === undefined) {
      throw new TypeError("A gift must not be null.");
    }
    if (!donorById.has(gift.donorId)) {
      throw new TypeError(`Gift ${gift.id} references unknown donor ${gift.donorId}.`);
    }
    if (!giftsByDonor.has(gift.donorId)) {
      giftsByDonor.set(gift.donorId, []);
    }
    giftsByDonor.get(gift.donorId).push(gift);
  }
  return giftsByDonor;
}

/**
 * Selects and orders the household gifts that belong to the statement year.
 *
 * @param {import("./households.js").Household} household The household.
 * @param {Map<string, import("./models.js").Gift[]>} giftsByDonor Gifts by donor id.
 * @param {number} year The statement year.
 * @returns {{ includedByMember: Map<string, import("./models.js").Gift[]>, householdGifts: import("./models.js").Gift[], excludedGiftCount: number }} The selection.
 */
function selectHouseholdGifts(household, giftsByDonor, year) {
  const includedByMember = new Map();
  const householdGifts = [];
  let excludedGiftCount = 0;
  for (const member of household.members) {
    const donorGifts = giftsByDonor.get(member.donor.id) ?? [];
    const included = [];
    for (const gift of donorGifts) {
      if (yearOf(gift.date) === year) {
        included.push(gift);
      } else {
        excludedGiftCount += 1;
      }
    }
    included.sort(compareGifts);
    includedByMember.set(member.donor.id, included);
    householdGifts.push(...included);
  }
  return { includedByMember, householdGifts, excludedGiftCount };
}

/**
 * Builds statement lines for a household's included gifts.
 *
 * @param {import("./households.js").Household} household The household.
 * @param {Map<string, import("./models.js").Gift[]>} includedByMember Included gifts by donor id.
 * @param {import("./models.js").Organization} organization The organization.
 * @param {StatementOptions} options The options.
 * @returns {StatementLine[]} The lines.
 */
function buildLines(household, includedByMember, organization, options) {
  const lines = [];
  for (const member of household.members) {
    const included = includedByMember.get(member.donor.id);
    for (const gift of included) {
      lines.push(buildLine(organization, member.donor.id, gift, options));
    }
  }
  return lines;
}

/**
 * Builds one statement line for a gift.
 *
 * @param {import("./models.js").Organization} organization The organization.
 * @param {string} donorId The donor id.
 * @param {import("./models.js").Gift} gift The gift.
 * @param {StatementOptions} options The options.
 * @returns {StatementLine} The line.
 * @throws {TypeError} When a cash-type gift has no amount.
 */
function buildLine(organization, donorId, gift, options) {
  const rules = evaluateReceiptRules(organization, gift, options.texts);
  return new StatementLine({
    receiptNumber: options.numbering.next(),
    donorId,
    giftId: gift.id,
    giftDate: gift.date,
    kind: gift.kind,
    amountMinor: gift.amountMinor ?? null,
    nonCashDescription: rules.nonCashDescription,
    deductibleMinor: deductibleMinorFor(gift, options, organization),
    acknowledgment: rules.acknowledgment,
    path: rules.path,
    statement: rules.statement,
  });
}

/**
 * Computes the deductible amount for a statement line.
 *
 * @param {import("./models.js").Gift} gift The gift.
 * @param {StatementOptions} options The options.
 * @param {import("./models.js").Organization} organization The organization.
 * @returns {number | null} The deductible minor amount, or null for non-cash gifts.
 * @throws {TypeError} When a cash-type gift has no amount.
 */
function deductibleMinorFor(gift, options, organization) {
  if (gift.kind === GiftKind.NonCash) {
    return null;
  }
  if (gift.amountMinor === null || gift.amountMinor === undefined) {
    throw new TypeError(`Gift ${gift.id} is a cash-type gift without amountMinor.`);
  }
  return QuidProQuo.evaluate(gift, options.texts, organization.isReligiousOrg).deductibleMinor;
}

/**
 * Collects statement findings in stable order.
 *
 * @param {import("./households.js").Household} household The household.
 * @param {number} year The statement year.
 * @param {number} excludedGiftCount The number of gifts outside the year.
 * @param {StatementLine[]} lines The statement lines.
 * @param {string} issuedOn The issue date.
 * @param {string | null | undefined} deadline The filing deadline.
 * @returns {ReceiptFinding[]} The sorted findings.
 */
function statementFindings(household, year, excludedGiftCount, lines, issuedOn, deadline) {
  const findings = [];
  addMissingStatementFindings(findings, lines);
  addExcludedGiftFinding(findings, household.id, year, excludedGiftCount);
  addNoGiftFinding(findings, household.id, year, lines);
  addLateAcknowledgmentFindings(findings, household.id, lines, issuedOn, deadline);
  findings.sort(compareFindings);
  return findings;
}

/**
 * Adds a finding for each line whose statement is empty.
 *
 * @param {ReceiptFinding[]} findings The findings to append to.
 * @param {StatementLine[]} lines The statement lines.
 */
function addMissingStatementFindings(findings, lines) {
  for (const line of lines) {
    if (line.statement.trim() !== "") {
      continue;
    }
    findings.push(new ReceiptFinding({
      code: "statement.gift-missing-statement",
      severity: "error",
      message: `Statement line for gift ${line.giftId} has no goods or services statement.`,
      subjectId: line.giftId,
    }));
  }
}

/**
 * Adds an info finding when gifts were excluded because they fall outside the year.
 *
 * @param {ReceiptFinding[]} findings The findings to append to.
 * @param {string} householdId The household id.
 * @param {number} year The statement year.
 * @param {number} excludedGiftCount The number of excluded gifts.
 */
function addExcludedGiftFinding(findings, householdId, year, excludedGiftCount) {
  if (excludedGiftCount <= 0) {
    return;
  }
  findings.push(new ReceiptFinding({
    code: "statement.gifts-outside-year",
    severity: "info",
    message: `Statement for ${year} leaves out ${excludedGiftCount} gift(s) dated outside the year.`,
    subjectId: householdId,
  }));
}

/**
 * Adds an info finding when a household has no gifts in the year.
 *
 * @param {ReceiptFinding[]} findings The findings to append to.
 * @param {string} householdId The household id.
 * @param {number} year The statement year.
 * @param {StatementLine[]} lines The statement lines.
 */
function addNoGiftFinding(findings, householdId, year, lines) {
  if (lines.length > 0) {
    return;
  }
  findings.push(new ReceiptFinding({
    code: "statement.no-gifts",
    severity: "info",
    message: `Household ${householdId} has no gifts in ${year}; the statement is still issued.`,
    subjectId: householdId,
  }));
}

/**
 * Adds warnings for required acknowledgments issued after the filing deadline.
 *
 * @param {ReceiptFinding[]} findings The findings to append to.
 * @param {string} householdId The household id.
 * @param {StatementLine[]} lines The statement lines.
 * @param {string} issuedOn The issue date.
 * @param {string | null | undefined} deadline The filing deadline.
 */
function addLateAcknowledgmentFindings(findings, householdId, lines, issuedOn, deadline) {
  if (deadline === null || deadline === undefined || issuedOn <= deadline) {
    return;
  }
  for (const line of lines) {
    if (line.acknowledgment !== AcknowledgmentLevel.Required) {
      continue;
    }
    findings.push(new ReceiptFinding({
      code: "statement.over-250-without-acknowledgment",
      severity: "warning",
      message: `Statement for household ${householdId} was issued on ${issuedOn}, after the donor's likely filing deadline of ${deadline}, so gift ${line.giftId} may not have a timely acknowledgment.`,
      subjectId: line.giftId,
    }));
  }
}

/**
 * Computes statement totals.
 *
 * @param {StatementLine[]} lines The statement lines.
 * @returns {{ cashTotalMinor: number, deductibleTotalMinor: number, nonCashCount: number }} The totals.
 */
function statementTotals(lines) {
  let cashTotalMinor = 0;
  let deductibleTotalMinor = 0;
  let nonCashCount = 0;
  for (const line of lines) {
    if (line.kind === GiftKind.NonCash) {
      nonCashCount += 1;
      continue;
    }
    cashTotalMinor += line.amountMinor;
    deductibleTotalMinor += line.deductibleMinor;
  }
  return { cashTotalMinor, deductibleTotalMinor, nonCashCount };
}

/**
 * Proves the included gifts of one household share one currency and that it is US dollars, so no statement adds
 * dollars to another currency.
 *
 * @param {string} householdId The household.
 * @param {import("./models.js").Gift[]} included The included gifts.
 * @throws {TypeError} The currencies differ, or one is not USD.
 */
function requireOneCurrency(householdId, included) {
  const currencies = [];
  for (const gift of included) {
    if (!currencies.includes(gift.currency)) {
      currencies.push(gift.currency);
    }
  }

  if (currencies.length > 1) {
    currencies.sort(ordinal);
    throw new TypeError(`Statement for household ${householdId} mixes currencies ${currencies[0]} and ${currencies[1]}.`);
  }
  if (currencies.length === 1 && currencies[0] !== "USD") {
    throw new TypeError(`Gift ${included[0].id} currency ${included[0].currency} is not USD; IRS receipt rules apply to USD only.`);
  }
}

/**
 * Orders gifts by date, then gift id ordinally, so the same gifts always print the same way.
 *
 * @param {import("./models.js").Gift} left The first gift.
 * @param {import("./models.js").Gift} right The second gift.
 * @returns {number} A negative, zero or positive number.
 */
function compareGifts(left, right) {
  if (left.date !== right.date) {
    return left.date < right.date ? -1 : 1;
  }
  return ordinal(left.id, right.id);
}

