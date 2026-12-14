// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { readdirSync, readFileSync } from "node:fs";
import {
  Donor,
  FixedClock,
  Gift,
  GiftBenefit,
  HouseholdOptions,
  InMemoryReceiptNumbering,
  Organization,
  PostalAddress,
  ReceiptBuilder,
  ReceiptOptions,
  ReceiptTemplate,
  StatementBuilder,
  StatementOptions,
  StatementTemplate,
  StatementTexts,
  addDays,
  toJsonText,
} from "../src/index.js";

/**
 * Reads the shared fixtures of the .NET test project, one folder per case. `input.json` holds the models a stack must
 * build and the other files hold the exact output that stack must produce, so one reviewed edit holds both stacks to
 * the same bytes.
 */
export const FIXTURE_ROOT = new URL(
  "../../../dotnet/AnointedAutomation.DonationReceipts.Tests/Fixtures/",
  import.meta.url,
);

/** The one case whose input is not stored, because a 2,000 entry file would be noise. */
export const GENERATED_CASE = "statement-2000-gifts";

/**
 * Every case name, sorted ordinally.
 *
 * @returns {string[]} The folder names of the shared fixtures.
 */
export function caseNames() {
  return readdirSync(FIXTURE_ROOT, { withFileTypes: true })
    .filter((entry) => entry.isDirectory())
    .map((entry) => entry.name)
    .sort();
}

/**
 * Reads one expected output file of a case exactly as it is stored.
 *
 * @param {string} caseName The case folder name.
 * @param {string} fileName The file inside the folder.
 * @returns {string} The expected text, unchanged.
 */
export function expected(caseName, fileName) {
  return readFileSync(new URL(`${caseName}/${fileName}`, FIXTURE_ROOT), "utf8");
}

/**
 * Lists the files stored in one case folder, sorted ordinally.
 *
 * @param {string} caseName The case folder name.
 * @returns {string[]} The file names.
 */
export function storedFiles(caseName) {
  return readdirSync(new URL(`${caseName}/`, FIXTURE_ROOT)).sort();
}

/**
 * Reads the models a case asks a stack to build, so a test can tell a receipt case from a statement case. The one
 * generated case is built here rather than read from a file it does not have.
 *
 * @param {string} caseName The case folder name.
 * @returns {object} The parsed input file.
 */
export function inputOf(caseName) {
  if (caseName === GENERATED_CASE) {
    return generatedCase();
  }

  return JSON.parse(readFileSync(new URL(`${caseName}/input.json`, FIXTURE_ROOT), "utf8"));
}

/**
 * Builds one case and renders the files the npm stack produces for it.
 *
 * @param {string} caseName The case folder name.
 * @returns {{ outputs: Map<string, string>, householdIds: string[] }} The rendered files and the household ids.
 */
export function renderCase(caseName) {
  const input = inputOf(caseName);

  const rendered = input.kind === "receipt" ? renderReceipt(input) : renderStatement(input);
  if (caseName === GENERATED_CASE) {
    // The 2,000 line HTML and plain text are covered by the two smaller statement cases, so only the list is stored.
    for (const fileName of [...rendered.outputs.keys()]) {
      if (fileName !== "statements.json") {
        rendered.outputs.delete(fileName);
      }
    }
  }

  return rendered;
}

/**
 * Renders a `receipt` case: one acknowledgment as JSON, HTML and plain text.
 *
 * @param {object} input The parsed input file.
 * @returns {{ outputs: Map<string, string>, householdIds: string[] }} The rendered files.
 */
function renderReceipt(input) {
  const organization = organizationOf(input.organization);
  const donors = input.donors.map(donorOf);
  const gifts = input.gifts.map(giftOf);
  const numbering = new InMemoryReceiptNumbering({ prefix: input.numbering.prefix, start: input.numbering.start });
  const options = new ReceiptOptions({
    texts: StatementTexts.pub1771,
    clock: new FixedClock({ today: input.clock }),
    numbering,
    donorFilingDeadline: input.donorFilingDeadline,
  });

  const receipt = ReceiptBuilder.build(organization, donors[0], gifts[0], options);
  const template = new ReceiptTemplate();
  const outputs = new Map();
  outputs.set("receipt.json", `${receipt.toJson()}\n`);
  outputs.set("receipt.html", template.renderHtml(receipt));
  outputs.set("receipt.txt", template.renderText(receipt));
  return { outputs, householdIds: [] };
}

/**
 * Renders a `statement` case: the statement list and each household's HTML and plain text.
 *
 * @param {object} input The parsed input file.
 * @returns {{ outputs: Map<string, string>, householdIds: string[] }} The rendered files.
 */
function renderStatement(input) {
  const organization = organizationOf(input.organization);
  const donors = input.donors.map(donorOf);
  const gifts = input.gifts.map(giftOf);
  const options = new StatementOptions({
    texts: StatementTexts.pub1771,
    clock: new FixedClock({ today: input.clock }),
    numbering: new InMemoryReceiptNumbering({ prefix: input.numbering.prefix, start: input.numbering.start }),
    households: new HouseholdOptions({
      groupByAddress: input.householdOptions.groupByAddress,
      mergeBySharedEmail: input.householdOptions.mergeBySharedEmail,
      stripPlusTag: input.householdOptions.stripPlusTag,
      doNotMerge: input.householdOptions.doNotMerge,
    }),
    donorFilingDeadline: input.donorFilingDeadline,
  });

  const statements = StatementBuilder.build(organization, donors, gifts, input.year, options);
  const template = new StatementTemplate();
  const outputs = new Map();
  outputs.set("statements.json", `${toJsonText(statements)}\n`);
  const householdIds = [];
  for (const statement of statements) {
    householdIds.push(statement.householdId);
    outputs.set(`statement-${statement.householdId}.html`, template.renderHtml(statement));
    outputs.set(`statement-${statement.householdId}.txt`, template.renderText(statement));
  }

  return { outputs, householdIds };
}

/**
 * Builds the generated 2,000 gift case from a fixed loop, as the .NET fixture loader does.
 *
 * @returns {object} The case, in the same shape as a parsed input file.
 */
function generatedCase() {
  const gifts = [];
  for (let i = 1; i <= 2000; i += 1) {
    gifts.push({
      id: `g${String(i).padStart(4, "0")}`,
      donorId: "donor-1",
      date: addDays("2026-01-01", (i - 1) % 365),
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
    donorFilingDeadline: null,
    householdOptions: { groupByAddress: false, mergeBySharedEmail: false, stripPlusTag: false, doNotMerge: [] },
    organization: {
      legalName: "Example Charity",
      ein: "12-3456789",
      address: {
        line1: "1 Example Way", line2: null, city: "Exampleville", region: "EX", postalCode: "00000", countryCode: "US",
      },
      isReligiousOrg: false,
      signerName: null,
      signerTitle: null,
    },
    donors: [{
      id: "donor-1",
      displayName: "Example Donor",
      familyName: "Donor",
      address: {
        line1: "1 Example Way", line2: null, city: "Exampleville", region: "EX", postalCode: "00000", countryCode: "US",
      },
      emails: [],
      householdId: null,
    }],
    gifts,
  };
}

/**
 * Builds an organization from a fixture entry.
 *
 * @param {object} entry The `organization` object.
 * @returns {Organization} The organization.
 */
function organizationOf(entry) {
  return new Organization({
    legalName: entry.legalName,
    ein: entry.ein,
    address: addressOf(entry.address),
    isReligiousOrg: entry.isReligiousOrg,
    signerName: entry.signerName,
    signerTitle: entry.signerTitle,
  });
}

/**
 * Builds a donor from a fixture entry.
 *
 * @param {object} entry The donor object.
 * @returns {Donor} The donor.
 */
function donorOf(entry) {
  return new Donor({
    id: entry.id,
    displayName: entry.displayName,
    familyName: entry.familyName,
    address: addressOf(entry.address),
    emails: entry.emails,
    householdId: entry.householdId,
  });
}

/**
 * Builds a gift, and its benefits, from a fixture entry.
 *
 * @param {object} entry The gift object.
 * @returns {Gift} The gift.
 */
function giftOf(entry) {
  return new Gift({
    id: entry.id,
    donorId: entry.donorId,
    date: entry.date,
    kind: entry.kind,
    amountMinor: entry.amountMinor,
    currency: entry.currency,
    description: entry.description,
    nonCashCategory: entry.nonCashCategory,
    fundOrNote: entry.fundOrNote,
    benefits: entry.benefits.map((benefit) => new GiftBenefit({
      description: benefit.description,
      fairMarketValueMinor: benefit.fairMarketValueMinor,
      isInsubstantial: benefit.isInsubstantial,
      isIntangibleReligious: benefit.isIntangibleReligious,
    })),
  });
}

/**
 * Builds a postal address from a fixture entry.
 *
 * @param {object} entry The address object.
 * @returns {PostalAddress} The address.
 */
function addressOf(entry) {
  return new PostalAddress({
    line1: entry.line1,
    line2: entry.line2,
    city: entry.city,
    region: entry.region,
    postalCode: entry.postalCode,
    countryCode: entry.countryCode,
  });
}
