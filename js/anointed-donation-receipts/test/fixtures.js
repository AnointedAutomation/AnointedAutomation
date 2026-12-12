// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { readdirSync, readFileSync } from "node:fs";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import {
  Donor,
  FixedClock,
  Gift,
  GiftBenefit,
  HouseholdOptions,
  HouseholdResolver,
  InMemoryReceiptNumbering,
  Organization,
  PostalAddress,
  ReceiptBuilder,
  StatementTexts,
  TemplateSections,
  HtmlReceiptTemplate,
  YearEndStatementBuilder,
} from "../src/index.js";

/**
 * The one case whose input is a fixed loop rather than a stored file, matching the .NET test.
 */
export const GENERATED_CASE = "statement-2000-gifts";

/** The stock template, so every fixture renders the same layout as the .NET package. */
const template = new HtmlReceiptTemplate({ sections: TemplateSections.Default, language: "en" });

/**
 * The fixture folders the .NET test project holds, read by relative URL exactly like the SEO parity test.
 *
 * @returns {string} The absolute path of the fixture folder.
 */
export function fixturesDirectory() {
  return fileURLToPath(new URL("../../../dotnet/AnointedAutomation.DonationReceipts.Tests/Fixtures/", import.meta.url));
}

/**
 * Lists every case folder, ordered ordinally.
 *
 * @returns {string[]} The case names.
 */
export function caseNames() {
  const directory = fixturesDirectory();
  return readdirSync(directory, { withFileTypes: true })
    .filter((entry) => entry.isDirectory())
    .map((entry) => entry.name)
    .sort((left, right) => (left < right ? -1 : left > right ? 1 : 0));
}

/**
 * Loads one case input.
 *
 * @param {string} caseName The case folder name.
 * @returns {object} The parsed input.
 */
export function loadInput(caseName) {
  return JSON.parse(readFileSync(join(fixturesDirectory(), caseName, "input.json"), "utf8"));
}

/**
 * Reads one committed expected file of a case.
 *
 * @param {string} caseName The case folder name.
 * @param {string} fileName The expected file name.
 * @returns {string} The file text.
 */
export function expected(caseName, fileName) {
  return readFileSync(join(fixturesDirectory(), caseName, fileName), "utf8");
}

/**
 * Lists the committed expected files of a case, ordered ordinally.
 *
 * @param {string} caseName The case folder name.
 * @returns {string[]} The file names, without input.json.
 */
export function expectedFileNames(caseName) {
  return readdirSync(join(fixturesDirectory(), caseName))
    .filter((name) => name !== "input.json")
    .sort((left, right) => (left < right ? -1 : left > right ? 1 : 0));
}

/**
 * Builds every expected file of one case, in the same shape the .NET runner produces.
 *
 * @param {object} input The case input.
 * @returns {Record<string, string>} The file name and text.
 */
export function outputs(input) {
  switch (input.kind) {
    case "receipt":
      return receiptOutputs(input);
    case "statement":
      return statementOutputs(input);
    case "household":
      return householdOutputs(input);
    default:
      throw new TypeError(`Unknown fixture kind: ${input.kind}.`);
  }
}

/**
 * @param {object} input
 * @returns {Record<string, string>}
 */
function receiptOutputs(input) {
  const organization = organizationOf(input);
  const donors = donorsOf(input);
  const receipts = buildReceipts(organization, donors, giftsOf(input), input);
  const entries = [...receipts.values()];
  if (entries.length !== 1) {
    throw new TypeError("A receipt case needs exactly one gift.");
  }

  const receipt = entries[0];
  return {
    "receipt.json": receipt.toJson(),
    "receipt.html": template.renderHtml(receipt),
    "receipt.txt": template.renderText(receipt),
  };
}

/**
 * @param {object} input
 * @returns {Record<string, string>}
 */
function statementOutputs(input) {
  const organization = organizationOf(input);
  const donors = donorsOf(input);
  const receipts = buildReceipts(organization, donors, giftsOf(input), input);
  const resolution = resolveHouseholds(donors, input);
  const statements = [];
  const files = {};

  for (const donor of donors) {
    const donorReceipts = [...receipts.values()].filter((receipt) => receipt.donorId === donor.id);
    if (donorReceipts.length === 0) {
      continue;
    }
    if (!donorReceipts.some((receipt) => Number(receipt.giftDate.slice(0, 4)) === input.year)) {
      continue;
    }

    const statement = YearEndStatementBuilder.build(organization, donor, donorReceipts, input.year);
    statements.push(statement.toJson());
    const householdId = resolution.get(donor.id);
    files[`statement-${householdId}.html`] = template.renderHtml(statement);
    files[`statement-${householdId}.txt`] = template.renderText(statement);
  }

  files["statements.json"] = `[\n${statements.join(",\n")}\n]\n`;
  return files;
}

/**
 * @param {object} input
 * @returns {Record<string, string>}
 */
function householdOutputs(input) {
  const resolution = HouseholdResolver.resolve(donorsOf(input), householdOptionsOf(input));

  const households = resolution.households.map((household) => ({
    id: household.id,
    primary: household.primary.id,
    members: household.members.map((member) => ({ donorId: member.donor.id, reason: member.reason })),
  }));
  const findings = resolution.findings.map((finding) => ({
    code: finding.code,
    severity: finding.severity,
    message: finding.message,
    subjectId: finding.subjectId === undefined ? null : finding.subjectId,
  }));

  return { "households.json": `${JSON.stringify({ households, findings }, null, 2)}\n` };
}

/**
 * Builds one receipt per gift, numbered by gift id so input order never changes a number.
 *
 * @param {Organization} organization The charity.
 * @param {Donor[]} donors The donors, ordered by id.
 * @param {Gift[]} gifts The gifts, ordered by id.
 * @param {object} input The case input.
 * @returns {Map<string, import("../src/receipt.js").Receipt>} The receipts by gift id.
 */
function buildReceipts(organization, donors, gifts, input) {
  const donorById = new Map(donors.map((donor) => [donor.id, donor]));
  const options = {
    texts: StatementTexts.Pub1771,
    clock: new FixedClock({ today: input.clock }),
    numbering: new InMemoryReceiptNumbering({ prefix: input.numbering.prefix, start: input.numbering.start }),
    donorFilingDeadline: null,
  };

  const receipts = new Map();
  for (const gift of gifts) {
    receipts.set(gift.id, ReceiptBuilder.build(organization, donorById.get(gift.donorId), gift, options));
  }
  return receipts;
}

/**
 * @param {object} input
 * @returns {Organization}
 */
function organizationOf(input) {
  return new Organization({
    legalName: input.organization.legalName,
    ein: input.organization.ein,
    address: addressOf(input),
    isReligiousOrg: input.organization.isReligiousOrg,
    signerName: input.organization.signerName,
    signerTitle: input.organization.signerTitle,
  });
}

/**
 * @param {object} input
 * @returns {PostalAddress}
 */
function addressOf(input) {
  return new PostalAddress(input.address);
}

/**
 * @param {object} input
 * @returns {Donor[]}
 */
function donorsOf(input) {
  const address = addressOf(input);
  return input.donors
    .map((donor) => new Donor({
      id: donor.id,
      displayName: donor.displayName,
      familyName: donor.familyName,
      address,
      emails: donor.emails,
      householdId: donor.householdId,
    }))
    .sort((left, right) => (left.id < right.id ? -1 : left.id > right.id ? 1 : 0));
}

/**
 * @param {object} input
 * @returns {Gift[]}
 */
function giftsOf(input) {
  return input.gifts
    .map((gift) => new Gift({
      id: gift.id,
      donorId: gift.donorId,
      date: gift.date,
      kind: gift.kind,
      amountMinor: gift.amountMinor,
      currency: gift.currency,
      description: gift.description,
      nonCashCategory: gift.nonCashCategory,
      fundOrNote: gift.fundOrNote,
      benefits: gift.benefits.map((benefit) => new GiftBenefit(benefit)),
    }))
    .sort((left, right) => (left.id < right.id ? -1 : left.id > right.id ? 1 : 0));
}

/**
 * @param {object} input
 * @returns {HouseholdOptions}
 */
function householdOptionsOf(input) {
  const options = input.householdOptions;
  if (options === null || options === undefined) {
    return new HouseholdOptions({ groupByAddress: false, mergeBySharedEmail: false, stripPlusTag: false, doNotMerge: [] });
  }
  return new HouseholdOptions({
    groupByAddress: options.groupByAddress,
    mergeBySharedEmail: options.mergeBySharedEmail,
    stripPlusTag: options.stripPlusTag,
    doNotMerge: options.doNotMerge,
  });
}

/**
 * @param {Donor[]} donors
 * @param {object} input
 * @returns {Map<string, string>} The household id of each donor.
 */
function resolveHouseholds(donors, input) {
  const result = HouseholdResolver.resolve(donors, householdOptionsOf(input));
  const idByDonorId = new Map();
  for (const household of result.households) {
    for (const member of household.members) {
      idByDonorId.set(member.donor.id, household.id);
    }
  }
  return idByDonorId;
}

/**
 * The 2,000-gift input the test writes itself, matching GeneratedInput.cs.
 *
 * @returns {object} The case input.
 */
export function twoThousandGifts() {
  const gifts = [];
  for (let i = 1; i <= 2000; i += 1) {
    gifts.push({
      id: `g${String(i).padStart(4, "0")}`,
      donorId: "donor-1",
      date: "2026-03-01",
      kind: "cash",
      amountMinor: 1000 + i,
      currency: "USD",
      description: null,
      nonCashCategory: "none",
      fundOrNote: null,
      benefits: [],
    });
  }

  return {
    kind: "statement",
    clock: "2027-01-15",
    numbering: { prefix: "R-", start: 1 },
    year: 2026,
    householdOptions: { groupByAddress: false, mergeBySharedEmail: false, stripPlusTag: false, doNotMerge: [] },
    organization: {
      legalName: "Example Community Fellowship",
      ein: "00-0000000",
      isReligiousOrg: false,
      signerName: "Pat Example",
      signerTitle: "Treasurer",
    },
    address: {
      line1: "1 Example Way",
      line2: null,
      city: "Exampleville",
      region: "EX",
      postalCode: "00000",
      countryCode: "US",
    },
    donors: [{ id: "donor-1", displayName: "Pat Example", familyName: "Example", emails: [], householdId: null }],
    gifts,
  };
}
