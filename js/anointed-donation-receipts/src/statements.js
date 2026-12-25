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
    if (!(options instanceof StatementOptions)) {
      throw new TypeError("StatementBuilder.build needs statement options.");
    }
    if (!Number.isInteger(year) || year < 1 || year > 9999) {
      throw new TypeError("The year must be a four-digit calendar year.");
    }

    const donorById = indexDonors(donors);
    const giftsByDonor = indexGiftsByDonor(gifts, donorById);

    const households = HouseholdResolver.resolve([...donorById.values()], options.households);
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
 * Indexes the donors by id, refusing a null donor or a repeated id.
 *
 * @param {import("./models.js").Donor[]} donors The donors.
 * @returns {Map<string, import("./models.js").Donor>} The donors by id, in input order.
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
 * Groups the gifts by donor id, refusing a null gift or a gift for an unknown donor.
 *
 * @param {import("./models.js").Gift[]} gifts The gifts.
 * @param {Map<string, import("./models.js").Donor>} donorById The known donors by id.
 * @returns {Map<string, import("./models.js").Gift[]>} The gifts of each donor.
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
  const split = splitGiftsByYear(household, giftsByDonor, year);
  requireOneCurrency(household.id, split.householdGifts);

  const lines = [];
  const findings = [];
  for (const member of household.members) {
    appendMemberLines(organization, member, split.includedByMember.get(member.donor.id), options, lines, findings);
  }

  addHouseholdFindings(findings, household, lines, year, split.excludedGiftCount, issuedOn, options.donorFilingDeadline);
  findings.sort(compareFindings);
  const totals = sumLineTotals(lines);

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
    excludedGiftCount: split.excludedGiftCount,
    findings,
  });
}

/**
 * Splits each member's gifts into those in the year and those outside, keeping date then id order.
 *
 * @param {import("./households.js").Household} household The household.
 * @param {Map<string, import("./models.js").Gift[]>} giftsByDonor The gifts of each donor.
 * @param {number} year The calendar year.
 * @returns {{includedByMember: Map<string, import("./models.js").Gift[]>, householdGifts: import("./models.js").Gift[], excludedGiftCount: number}} The split.
 */
function splitGiftsByYear(household, giftsByDonor, year) {
  let excludedGiftCount = 0;
  const includedByMember = new Map();
  const householdGifts = [];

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
 * Adds one statement line per gift of one member, with the missing-statement finding it carries.
 *
 * @param {import("./models.js").Organization} organization The charity.
 * @param {import("./households.js").HouseholdMember} member The household member.
 * @param {import("./models.js").Gift[]} included The member's gifts in the year.
 * @param {StatementOptions} options The options.
 * @param {StatementLine[]} lines The lines collected so far.
 * @param {import("./models.js").ReceiptFinding[]} findings The findings collected so far.
 */
function appendMemberLines(organization, member, included, options, lines, findings) {
  for (const gift of included) {
    lines.push(buildLine(organization, member, gift, options, findings));
  }
}

/**
 * Builds one statement line for one gift and records a missing-statement finding when the statement is blank.
 *
 * @param {import("./models.js").Organization} organization The charity.
 * @param {import("./households.js").HouseholdMember} member The household member.
 * @param {import("./models.js").Gift} gift The gift.
 * @param {StatementOptions} options The options.
 * @param {import("./models.js").ReceiptFinding[]} findings The findings collected so far.
 * @returns {StatementLine} The line.
 * @throws {TypeError} A cash-type gift has no amount.
 */
function buildLine(organization, member, gift, options, findings) {
  const rules = evaluateReceiptRules(organization, gift, options.texts);
  const deductibleMinor = deductibleFor(organization, gift, options.texts);

  if (rules.statement.trim() === "") {
    findings.push(new ReceiptFinding({
      code: "statement.gift-missing-statement",
      severity: "error",
      message: `Statement line for gift ${gift.id} has no goods or services statement.`,
      subjectId: gift.id,
    }));
  }

  return new StatementLine({
    receiptNumber: options.numbering.next(),
    donorId: member.donor.id,
    giftId: gift.id,
    giftDate: gift.date,
    kind: gift.kind,
    amountMinor: gift.amountMinor ?? null,
    nonCashDescription: rules.nonCashDescription,
    deductibleMinor,
    acknowledgment: rules.acknowledgment,
    path: rules.path,
    statement: rules.statement,
  });
}

/**
 * Computes the deductible amount of a cash-type gift, or null for a non-cash gift.
 *
 * @param {import("./models.js").Organization} organization The charity.
 * @param {import("./models.js").Gift} gift The gift.
 * @param {StatementTexts} texts The statement table.
 * @returns {number | null} The deductible amount, or null.
 * @throws {TypeError} A cash-type gift has no amount.
 */
function deductibleFor(organization, gift, texts) {
  if (gift.kind === GiftKind.NonCash) {
    return null;
  }
  if (gift.amountMinor === null || gift.amountMinor === undefined) {
    throw new TypeError(`Gift ${gift.id} is a cash-type gift without amountMinor.`);
  }
  return QuidProQuo.evaluate(gift, texts, organization.isReligiousOrg).deductibleMinor;
}

/**
 * Adds the household-level findings: gifts outside the year, no gifts, and late required acknowledgments.
 *
 * @param {import("./models.js").ReceiptFinding[]} findings The findings collected so far.
 * @param {import("./households.js").Household} household The household.
 * @param {StatementLine[]} lines The statement lines.
 * @param {number} year The calendar year.
 * @param {number} excludedGiftCount The count of gifts outside the year.
 * @param {string} issuedOn The issue date.
 * @param {string | null | undefined} deadline The donor's likely filing deadline.
 */
function addHouseholdFindings(findings, household, lines, year, excludedGiftCount, issuedOn, deadline) {
  if (excludedGiftCount > 0) {
    findings.push(new ReceiptFinding({
      code: "statement.gifts-outside-year",
      severity: "info",
      message: `Statement for ${year} leaves out ${excludedGiftCount} gift(s) dated outside the year.`,
      subjectId: household.id,
    }));
  }

  if (lines.length === 0) {
    findings.push(new ReceiptFinding({
      code: "statement.no-gifts",
      severity: "info",
      message: `Household ${household.id} has no gifts in ${year}; the statement is still issued.`,
      subjectId: household.id,
    }));
  }

  if (deadline !== null && deadline !== undefined && issuedOn > deadline) {
    addLateAcknowledgmentFindings(findings, household, lines, issuedOn, deadline);
  }
}

/**
 * Adds one warning per required line when the statement was issued after the donor's filing deadline.
 *
 * @param {import("./models.js").ReceiptFinding[]} findings The findings collected so far.
 * @param {import("./households.js").Household} household The household.
 * @param {StatementLine[]} lines The statement lines.
 * @param {string} issuedOn The issue date.
 * @param {string} deadline The donor's likely filing deadline.
 */
function addLateAcknowledgmentFindings(findings, household, lines, issuedOn, deadline) {
  for (const line of lines) {
    if (line.acknowledgment === AcknowledgmentLevel.Required) {
      findings.push(new ReceiptFinding({
        code: "statement.over-250-without-acknowledgment",
        severity: "warning",
        message: `Statement for household ${household.id} was issued on ${issuedOn}, after the donor's likely filing deadline of ${deadline}, so gift ${line.giftId} may not have a timely acknowledgment.`,
        subjectId: line.giftId,
      }));
    }
  }
}

/**
 * Sums the cash lines and counts the non-cash lines of one statement.
 *
 * @param {StatementLine[]} lines The statement lines.
 * @returns {{cashTotalMinor: number, deductibleTotalMinor: number, nonCashCount: number}} The totals.
 */
function sumLineTotals(lines) {
  let cashTotalMinor = 0;
  let deductibleTotalMinor = 0;
  let nonCashCount = 0;
  for (const line of lines) {
    if (line.kind === GiftKind.NonCash) {
      nonCashCount += 1;
    } else {
      cashTotalMinor += line.amountMinor;
      deductibleTotalMinor += line.deductibleMinor;
    }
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

