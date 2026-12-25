// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import { HouseholdOptions, StatementBuilder } from "../src/index.js";
import { benefit, clock, donor, gift, numbering, organization, statementOptions } from "./sample.js";

/**
 * Proves one household's year becomes one statement whose lines are ordered by gift date and then gift id, whatever
 * order the gifts arrive in.
 */
test("lines are ordered by date then gift id", () => {
  const statements = StatementBuilder.build(
    organization(),
    [donor()],
    [gift({ id: "g0002", date: "2026-05-01", amountMinor: 5000 }), gift({ id: "g0001", date: "2026-04-01", amountMinor: 6000 })],
    2026,
    statementOptions(),
  );

  assert.equal(statements.length, 1);
  assert.deepEqual(statements[0].lines.map((line) => line.giftId), ["g0001", "g0002"]);
  assert.deepEqual(statements[0].lines.map((line) => line.receiptNumber), ["R-000001", "R-000002"]);
});

/**
 * Two cash gifts: one above the acknowledgment threshold, one with a benefit for the quid pro quo split.
 *
 * @returns {import("../src/index.js").Gift[]} The two gifts.
 */
function oneGiftWithBenefit() {
  return [
    gift({ id: "g0001", date: "2026-02-01", amountMinor: 25000 }),
    gift({ id: "g0002", date: "2026-03-01", amountMinor: 10000, benefits: [benefit()] }),
  ];
}

/**
 * Proves the cash total sums the payments, the deductible total subtracts each benefit value, and the non-cash count
 * carries property with no dollar total.
 */
test("the statement totals the year", () => {
  const statements = StatementBuilder.build(
    organization(),
    [donor()],
    [
      ...oneGiftWithBenefit(),
      gift({ id: "g0003", date: "2026-04-01", kind: "nonCash", amountMinor: null, description: "A used piano", nonCashCategory: "property" }),
    ],
    2026,
    statementOptions(),
  );

  assert.equal(statements[0].cashTotalMinor, 35000);
  assert.equal(statements[0].deductibleTotalMinor, 31000);
  assert.equal(statements[0].nonCashCount, 1);
  assert.equal(statements[0].lines[2].deductibleMinor, null);
  assert.equal(statements[0].lines[2].nonCashDescription, "Property: A used piano");
});

/**
 * Proves a gift dated outside the year is left out and counted, with one Info finding naming the year and the count,
 * rather than being moved into the year.
 */
test("a gift outside the year is left out and counted", () => {
  const statements = StatementBuilder.build(
    organization(),
    [donor()],
    [gift({ id: "g0001", date: "2025-12-31", amountMinor: 30000 }), gift({ id: "g0002", date: "2026-01-01", amountMinor: 20000 })],
    2026,
    statementOptions(),
  );

  assert.equal(statements[0].lines.length, 1);
  assert.equal(statements[0].excludedGiftCount, 1);
  assert.equal(statements[0].cashTotalMinor, 20000);
  assert.equal(statements[0].findings[0].code, "statement.gifts-outside-year");
  assert.equal(
    statements[0].findings[0].message,
    "Statement for 2026 leaves out 1 gift(s) dated outside the year.",
  );
  assert.equal(statements[0].findings[0].subjectId, "hh-donor-1");
});

/**
 * Proves a leap day keeps its own date on the statement line, so no date arithmetic can move it to 1 March.
 */
test("a leap day keeps its date", () => {
  const statements = StatementBuilder.build(
    organization(),
    [donor()],
    [gift({ id: "g0001", date: "2028-02-29", amountMinor: 50000 })],
    2028,
    statementOptions(),
  );

  assert.equal(statements[0].lines[0].giftDate, "2028-02-29");
  assert.equal(statements[0].year, 2028);
});

/**
 * Proves each line carries its gift's own acknowledgment level and statement, so one gift is judged one way.
 */
test("each line carries its own statement", () => {
  const statements = StatementBuilder.build(
    organization(),
    [donor()],
    oneGiftWithBenefit(),
    2026,
    statementOptions(),
  );

  assert.equal(statements[0].lines[0].acknowledgment, "required");
  assert.equal(statements[0].lines[0].path, "standard");
  assert.equal(statements[0].lines[1].acknowledgment, "recommended");
  assert.equal(statements[0].lines[1].path, "quidProQuo");
  assert.match(statements[0].lines[1].statement, /good-faith estimated value of \$40\.00\./u);
});

/**
 * Proves two donors with one explicit household id get one statement with both donor names and one combined cash
 * total.
 */
test("a household of two donors gets one statement", () => {
  const statements = StatementBuilder.build(
    organization(),
    [
      donor({ id: "donor-a", displayName: "Example Donor A", householdId: "house-7" }),
      donor({ id: "donor-b", displayName: "Example Donor B", householdId: "house-7" }),
    ],
    [gift({ id: "g0001", donorId: "donor-a", date: "2026-02-01", amountMinor: 25000 }),
      gift({ id: "g0002", donorId: "donor-b", date: "2026-03-01", amountMinor: 10000 })],
    2026,
    statementOptions(),
  );

  assert.equal(statements.length, 1);
  assert.equal(statements[0].householdId, "house-7");
  assert.deepEqual(statements[0].donorNames, ["Example Donor A", "Example Donor B"]);
  assert.equal(statements[0].cashTotalMinor, 35000);
});

/**
 * Proves a household with no gifts in the year still receives a statement, with one Info finding, so the donor is not
 * silently dropped.
 */
test("a household without gifts still gets a statement", () => {
  const statements = StatementBuilder.build(organization(), [donor()], [], 2026, statementOptions());

  assert.equal(statements.length, 1);
  assert.equal(statements[0].lines.length, 0);
  assert.equal(statements[0].findings[0].code, "statement.no-gifts");
  assert.equal(
    statements[0].findings[0].message,
    "Household hh-donor-1 has no gifts in 2026; the statement is still issued.",
  );
});

/**
 * Proves a household whose gifts mix currencies is refused with a message naming both, so no statement adds dollars
 * to another currency.
 */
test("mixed currencies throw", () => {
  assert.throws(
    () => StatementBuilder.build(
      organization(),
      [donor()],
      [gift({ id: "g0001", amountMinor: 10000 }), gift({ id: "g0002", currency: "EUR", amountMinor: 10000 })],
      2026,
      statementOptions(),
    ),
    /Statement for household hh-donor-1 mixes currencies EUR and USD\./u,
  );
});

/**
 * Proves a single gift in another currency is refused and the message names the gift, so the caller can find it.
 */
test("a non-USD statement throws", () => {
  assert.throws(
    () => StatementBuilder.build(
      organization(),
      [donor()],
      [gift({ amountMinor: 10000, currency: "EUR" })],
      2026,
      statementOptions(),
    ),
    /Gift gift-1 currency EUR is not USD; IRS receipt rules apply to USD only\./u,
  );
});

/**
 * Proves a gift that names a donor the caller did not pass is refused, so a statement never loses a gift silently.
 */
test("an unknown donor throws", () => {
  assert.throws(
    () => StatementBuilder.build(organization(), [donor()], [gift({ donorId: "donor-9" })], 2026, statementOptions()),
    /Gift gift-1 references unknown donor donor-9\./u,
  );
});

/**
 * Proves statements are ordered by household id while the receipt numbers follow the household build order (primary
 * donor id), which is what the .NET builder does.
 */
test("statements are ordered by household id", () => {
  const statements = StatementBuilder.build(
    organization(),
    [
      donor({ id: "donor-z", householdId: "house-z" }),
      donor({ id: "donor-a", householdId: "house-a" }),
    ],
    [gift({ id: "g0001", donorId: "donor-z", amountMinor: 10000 }), gift({ id: "g0002", donorId: "donor-a", amountMinor: 10000 })],
    2026,
    statementOptions(),
  );

  assert.deepEqual(statements.map((statement) => statement.householdId), ["house-a", "house-z"]);
  assert.deepEqual(statements.map((statement) => statement.lines[0].receiptNumber), ["R-000001", "R-000002"]);
});

/**
 * Proves the statement document carries the household, its donors, its signer and one numbered line per gift, which is
 * the shared fixture shape both stacks write.
 */
test("the statement document has the shared shape", () => {
  const statements = StatementBuilder.build(
    organization({ signerName: "Example Signer", signerTitle: "Treasurer" }),
    [donor()],
    [gift({ amountMinor: 25000 })],
    2026,
    statementOptions({ clock: clock("2027-01-15"), numbering: numbering() }),
  );

  assert.equal(
    statements[0].toJson(),
    `{
  "householdId": "hh-donor-1",
  "year": 2026,
  "issuedOn": "2027-01-15",
  "organizationName": "Example Charity",
  "organizationEin": "12-3456789",
  "signerName": "Example Signer",
  "signerTitle": "Treasurer",
  "primaryDonorId": "donor-1",
  "donorNames": [
    "Example Donor"
  ],
  "lines": [
    {
      "receiptNumber": "R-000001",
      "giftId": "gift-1",
      "donorId": "donor-1",
      "giftDate": "2026-12-01",
      "amountMinor": 25000,
      "nonCashDescription": null,
      "acknowledgment": "required",
      "path": "standard",
      "statement": "No goods or services were provided in exchange for this contribution."
    }
  ],
  "cashTotalMinor": 25000,
  "nonCashCount": 0,
  "findings": []
}`,
  );
});

/**
 * Proves the statement builder refuses a year outside 1 to 9999, so a statement cannot claim an impossible year.
 */
test("an impossible year throws", () => {
  assert.throws(
    () => StatementBuilder.build(organization(), [donor()], [], 0, statementOptions()),
    /The year must be a four-digit calendar year\./u,
  );
});

/**
 * Proves a required line issued after the donor's deadline adds one Warning per line, when the caller sets the
 * deadline.
 */
test("a late statement warns on every required line", () => {
  const statements = StatementBuilder.build(
    organization(),
    [donor()],
    [gift({ id: "g0001", amountMinor: 25000 }), gift({ id: "g0002", amountMinor: 10000 })],
    2026,
    statementOptions({
      donorFilingDeadline: "2027-01-01",
      households: new HouseholdOptions({ groupByAddress: false, mergeBySharedEmail: false, stripPlusTag: false, doNotMerge: [] }),
    }),
  );

  assert.equal(statements[0].findings.length, 1);
  assert.equal(statements[0].findings[0].code, "statement.over-250-without-acknowledgment");
  assert.equal(statements[0].findings[0].subjectId, "g0001");
});
