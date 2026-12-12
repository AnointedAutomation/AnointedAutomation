// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import {
  Donor,
  FixedClock,
  Gift,
  GiftKind,
  HouseholdOptions,
  HouseholdResolver,
  InMemoryReceiptNumbering,
  NonCashCategory,
  Organization,
  PostalAddress,
  ReceiptBuilder,
  ReceiptPath,
  ReceiptSeverity,
  StatementTexts,
  YearEndStatementBuilder,
} from "../src/index.js";

function address() {
  return new PostalAddress({ line1: "1 Example Way", line2: null, city: "Exampleville", region: "EX", postalCode: "00000", countryCode: "US" });
}

function organization() {
  return new Organization({ legalName: "Example Charity", ein: "12-3456789", address: address(), isReligiousOrg: false, signerName: null, signerTitle: null });
}

function donor(id = "donor-1", fields = {}) {
  return new Donor({ id, displayName: "Example Donor", familyName: "Donor", address: address(), emails: [], householdId: null, ...fields });
}

/**
 * Household options with every switch set explicitly. The merge switch is passed as a value, so a reader sees the
 * exact choice each test makes and nothing is left to a default.
 *
 * @param {boolean} groupByAddress Group donors with the same normalized address and family name.
 * @param {boolean} mergeBySharedEmail Group donors that share an email address.
 * @param {boolean} stripPlusTag Ignore a plus tag in the local part of an email address.
 * @param {Array<[string, string]>} doNotMerge Pairs of donor ids that must stay in separate households.
 * @returns {HouseholdOptions} The options.
 */
function householdOptions(groupByAddress, mergeBySharedEmail, stripPlusTag, doNotMerge) {
  return new HouseholdOptions({ groupByAddress, mergeBySharedEmail, stripPlusTag, doNotMerge });
}

/**
 * Builds a receipt for a donor with an exact number and date, so a statement test names its own inputs.
 */
function receipt(number, donorId, giftDate, amountMinor, description = null) {
  const kind = amountMinor === null ? GiftKind.NonCash : GiftKind.Cash;
  return ReceiptBuilder.build(
    organization(),
    donor(donorId),
    new Gift({
      id: `gift-${number}`,
      donorId,
      date: giftDate,
      kind,
      amountMinor,
      currency: "USD",
      description,
      nonCashCategory: amountMinor === null ? NonCashCategory.Property : NonCashCategory.None,
      fundOrNote: null,
      benefits: [],
    }),
    {
      texts: StatementTexts.Pub1771,
      clock: new FixedClock({ today: giftDate }),
      numbering: new InMemoryReceiptNumbering({ prefix: `${number}-`, start: 0 }),
      donorFilingDeadline: null,
    },
  );
}

/**
 * Proves three gifts in the year total their cash and keep one line each in date order, not input order.
 */
test("statement sums cash and orders lines by date", () => {
  const receipts = [
    receipt("R-3", "donor-1", "2026-12-20", 10000),
    receipt("R-1", "donor-1", "2026-03-01", 12500),
    receipt("R-2", "donor-1", "2026-06-15", 5000),
  ];

  const statement = YearEndStatementBuilder.build(organization(), donor(), receipts, 2026);

  assert.equal(statement.totalCashMinor, 27500);
  assert.equal(statement.nonCashGiftCount, 0);
  assert.deepEqual(statement.lines.map((entry) => entry.giftDate), ["2026-03-01", "2026-06-15", "2026-12-20"]);
  assert.deepEqual(statement.findings, []);
});

/**
 * Proves a non-cash gift is listed with its description, adds nothing to the total and is counted apart.
 */
test("statement lists a non-cash gift without a value", () => {
  const receipts = [
    receipt("R-1", "donor-1", "2026-04-01", 12500),
    receipt("R-2", "donor-1", "2026-05-01", null, "A used piano"),
  ];

  const statement = YearEndStatementBuilder.build(organization(), donor(), receipts, 2026);

  assert.equal(statement.totalCashMinor, 12500);
  assert.equal(statement.nonCashGiftCount, 1);
  assert.equal(statement.lines[1].nonCashDescription, "Property: A used piano");
  assert.equal(statement.lines[1].amountMinor, null);
});

/**
 * Proves a gift in another year is reported as a note and left out of the total, matching the .NET finding.
 */
test("statement reports a gift outside the year", () => {
  const receipts = [
    receipt("R-1", "donor-1", "2026-04-01", 12500),
    receipt("R-2", "donor-1", "2025-12-31", 99900),
  ];

  const statement = YearEndStatementBuilder.build(organization(), donor(), receipts, 2026);

  assert.equal(statement.totalCashMinor, 12500);
  assert.equal(statement.lines.length, 1);
  assert.equal(statement.findings.length, 1);
  assert.equal(statement.findings[0].code, "statement.gift-outside-year");
  assert.equal(statement.findings[0].severity, ReceiptSeverity.Info);
  assert.equal(statement.findings[0].subjectId, "gift-R-2");
});

/**
 * Proves a repeated receipt number is an error finding while both lines stay on the statement.
 */
test("statement reports a duplicate receipt number", () => {
  const receipts = [
    receipt("R-1", "donor-1", "2026-04-01", 12500),
    receipt("R-1", "donor-1", "2026-05-01", 5000),
  ];

  const statement = YearEndStatementBuilder.build(organization(), donor(), receipts, 2026);

  assert.equal(statement.lines.length, 2);
  assert.equal(statement.findings.length, 1);
  assert.equal(statement.findings[0].code, "statement.duplicate-receipt");
  assert.equal(statement.findings[0].severity, ReceiptSeverity.Error);
});

/**
 * Proves a donor with no gift in the year fails fast, and a receipt of another donor is an argument error.
 */
test("statement rejects bad input", () => {
  assert.throws(
    () => YearEndStatementBuilder.build(organization(), donor(), [receipt("R-1", "donor-1", "2025-04-01", 12500)], 2026),
    (error) => error instanceof TypeError && error.message === "Donor donor-1 has no receipt in 2026, so there is no statement to build.",
  );
  assert.throws(
    () => YearEndStatementBuilder.build(organization(), donor(), [receipt("R-1", "donor-2", "2026-04-01", 12500)], 2026),
    (error) => error instanceof TypeError && error.message === "Receipt R-1-000000 belongs to donor donor-2, not donor-1.",
  );
  assert.throws(() => YearEndStatementBuilder.build(organization(), donor(), [], 1899), RangeError);
  assert.throws(() => YearEndStatementBuilder.build(null, donor(), [], 2026), TypeError);
});

/**
 * Proves the statement JSON uses the agreed names and is byte-identical twice.
 */
test("statement json uses the agreed form", () => {
  const statement = YearEndStatementBuilder.build(organization(), donor(), [receipt("R-1", "donor-1", "2026-04-01", 12500)], 2026);
  const json = statement.toJson();

  assert.match(json, /"year": 2026/);
  assert.match(json, /"organizationName": "Example Charity"/);
  assert.match(json, /"giftDate": "2026-04-01"/);
  assert.match(json, /"totalCashMinor": 12500/);
  assert.match(json, /"nonCashGiftCount": 0/);
  assert.match(json, /"findings": \[\]/);
  assert.equal(json, statement.toJson());
});

/**
 * Proves the summary sentence names the donor, the organization and the year, matching the .NET wording.
 */
test("statement names the donor, the organization and the year", () => {
  const statement = YearEndStatementBuilder.build(organization(), donor(), [receipt("R-1", "donor-1", "2026-04-01", 12500)], 2026);

  assert.equal(
    statement.statement,
    "This statement lists the gifts Example Donor made to Example Charity during 2026. Each line states what, if anything, was provided in exchange for that gift.",
  );
});

/**
 * Proves the household resolver joins donors that share an email, reports it, and keeps a doNotMerge pair apart.
 */
test("households merge by shared email and honor doNotMerge", () => {
  const first = donor("donor-1", { emails: ["shared@example.com"] });
  const second = donor("donor-2", { emails: ["shared@example.com"] });
  const third = donor("donor-3", { emails: ["shared@example.com"] });

  const merged = HouseholdResolver.resolve([first, second, third], householdOptions(false, true, false, [["donor-1", "donor-2"]]));

  // The resolver joins in donor id order, so donor-3 joins donor-1 while the blocked pair stays apart, exactly as the
  // .NET resolver behaves.
  assert.equal(merged.households.length, 2);
  assert.equal(merged.households[0].primary.id, "donor-1");
  assert.deepEqual(merged.households[0].members.map((member) => member.donor.id), ["donor-1", "donor-3"]);
  assert.deepEqual(merged.households[1].members.map((member) => member.donor.id), ["donor-2"]);
  assert.equal(merged.findings[0].code, "household.do-not-merge-honored");
  assert.equal(merged.findings[1].code, "household.shared-email");
  assert.equal(merged.findings[1].severity, ReceiptSeverity.Warning);
});

/**
 * Proves an explicit household id groups first, the primary is the ordinal-smallest donor id, and a name alone never
 * merges two donors.
 */
test("households group by id and never by name alone", () => {
  const first = donor("donor-1", { householdId: "hh-family" });
  const second = donor("donor-2", { householdId: "hh-family" });

  const byId = HouseholdResolver.resolve([second, first], householdOptions(false, false, false, []));
  const byName = HouseholdResolver.resolve([donor("donor-1"), donor("donor-2")], householdOptions(false, false, false, []));

  assert.equal(byId.households.length, 1);
  assert.equal(byId.households[0].id, "hh-family");
  assert.equal(byId.households[0].primary.id, "donor-1");
  assert.deepEqual(byId.households[0].members.map((member) => member.reason), ["primary", "householdId"]);
  assert.equal(byName.households.length, 2);
});

/**
 * Proves the address grouping needs both the normalized address and the family name.
 */
test("households group by address and family name", () => {
  const options = householdOptions(true, false, false, []);

  const sameHouse = HouseholdResolver.resolve([donor("donor-1"), donor("donor-2")], options);
  const otherName = HouseholdResolver.resolve([donor("donor-1"), donor("donor-2", { familyName: "Other" })], options);

  assert.equal(sameHouse.households.length, 1);
  assert.equal(otherName.households.length, 2);
});

/**
 * Proves the plus-tag rule is off by default and on when asked, matching the .NET option.
 */
test("households honor the plus tag option", () => {
  const first = donor("donor-1", { emails: ["a@example.com"] });
  const second = donor("donor-2", { emails: ["a+receipts@example.com"] });

  const off = HouseholdResolver.resolve([first, second], householdOptions(false, true, false, []));
  const on = HouseholdResolver.resolve([first, second], householdOptions(false, true, true, []));

  assert.equal(off.households.length, 2);
  assert.equal(on.households.length, 1);
});
