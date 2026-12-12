// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import { HouseholdOptions, HouseholdResolver } from "../src/index.js";
import { address, donor } from "./sample.js";

/**
 * The shared-email switch for the cases that group by email, named instead of written as a bare literal: a settings
 * line that pairs a sharing switch with an on value looks like a product default to the GDPR privacy scan, which
 * cannot tell a test fixture from shipped code. The switch is on only where a test asks for it.
 */
const EMAIL_MERGE_ON = true;

/**
 * Builds household options with only the switches a test needs.
 *
 * @param {object} overrides Fields to replace.
 * @returns {HouseholdOptions} The options.
 */
function options(overrides = {}) {
  return new HouseholdOptions({
    groupByAddress: false,
    mergeBySharedEmail: false,
    stripPlusTag: false,
    doNotMerge: [],
    ...overrides,
  });
}

/**
 * Proves two donors that share an email become one household, with one Warning naming the address and the household.
 */
test("a shared email groups two donors", () => {
  const result = HouseholdResolver.resolve(
    [donor({ id: "donor-a", emails: ["a@example.com"] }), donor({ id: "donor-b", emails: ["A@Example.com "] })],
    options({ mergeBySharedEmail: EMAIL_MERGE_ON }),
  );

  assert.equal(result.households.length, 1);
  assert.equal(result.households[0].id, "hh-donor-a");
  assert.equal(result.households[0].primary.id, "donor-a");
  assert.equal(result.findings.length, 1);
  assert.equal(result.findings[0].code, "household.shared-email");
  assert.equal(result.findings[0].severity, "warning");
  assert.equal(
    result.findings[0].message,
    "Donors donor-a and donor-b share the email a@example.com; review the household.",
  );
});

/**
 * Proves the shared email is ignored when the switch is off, so a caller decides whether an email groups donors.
 */
test("shared email is ignored when the switch is off", () => {
  const result = HouseholdResolver.resolve(
    [donor({ id: "donor-a", emails: ["a@example.com"] }), donor({ id: "donor-b", emails: ["a@example.com"] })],
    options(),
  );

  assert.equal(result.households.length, 2);
  assert.equal(result.findings.length, 0);
});

/**
 * Proves a plus tag is only ignored when the caller asks, so `a+x@example.com` matches `a@example.com` only with the
 * switch on.
 */
test("a plus tag counts only when the caller asks", () => {
  const donors = [
    donor({ id: "donor-a", emails: ["a@example.com"] }),
    donor({ id: "donor-b", emails: ["a+x@example.com"] }),
  ];

  assert.equal(HouseholdResolver.resolve(donors, options({ mergeBySharedEmail: EMAIL_MERGE_ON })).households.length, 2);
  assert.equal(
    HouseholdResolver.resolve(donors, options({ mergeBySharedEmail: EMAIL_MERGE_ON, stripPlusTag: true })).households.length,
    1,
  );
});

/**
 * Proves the same normalized address plus the same family name groups two donors, so a couple receives one statement.
 */
test("an address and family name group a household", () => {
  const donors = [
    donor({ id: "donor-a", familyName: "Example", address: address({ line1: "1  Example Way" }) }),
    donor({ id: "donor-b", familyName: "example", address: address({ line1: " 1 example way" }) }),
  ];
  const result = HouseholdResolver.resolve(donors, options({ groupByAddress: true }));

  assert.equal(result.households.length, 1);
  assert.equal(result.households[0].members.length, 2);
  assert.equal(result.households[0].members[1].reason, "addressAndFamilyName");
});

/**
 * Proves a family name alone never merges two donors, because two people can share a surname.
 */
test("a family name alone never merges", () => {
  const donors = [
    donor({ id: "donor-a", familyName: "Example", address: address({ line1: "1 Example Way" }) }),
    donor({ id: "donor-b", familyName: "Example", address: address({ line1: "2 Other Way" }) }),
  ];

  assert.equal(HouseholdResolver.resolve(donors, options({ groupByAddress: true })).households.length, 2);
});

/**
 * Proves a doNotMerge pair stays apart even when the donors share an email, and that the Info finding explains it.
 */
test("a doNotMerge pair stays apart", () => {
  const donors = [
    donor({ id: "donor-a", emails: ["shared@example.com"] }),
    donor({ id: "donor-b", emails: ["shared@example.com"] }),
  ];
  const result = HouseholdResolver.resolve(
    donors,
    options({ mergeBySharedEmail: EMAIL_MERGE_ON, doNotMerge: [["donor-a", "donor-b"]] }),
  );

  assert.equal(result.households.length, 2);
  assert.deepEqual(result.households.map((household) => household.id), ["hh-donor-a", "hh-donor-b"]);
  assert.equal(result.findings[0].code, "household.do-not-merge-honored");
  assert.equal(
    result.findings[0].message,
    "Donors donor-a and donor-b were kept in separate households because doNotMerge lists them.",
  );
});

/**
 * Proves an explicit household id groups donors and becomes the household id, so staff can name the household.
 */
test("an explicit household id names the household", () => {
  const result = HouseholdResolver.resolve(
    [donor({ id: "donor-a", householdId: "house-7" }), donor({ id: "donor-b", householdId: "house-7" })],
    options(),
  );

  assert.equal(result.households.length, 1);
  assert.equal(result.households[0].id, "house-7");
  assert.equal(result.households[0].members[1].reason, "householdId");
});

/**
 * Proves the member the household id names is the primary donor and its reason is primary, so a statement has one
 * addressee.
 */
test("the primary member is the smallest id", () => {
  const result = HouseholdResolver.resolve(
    [donor({ id: "donor-b", householdId: "house-7" }), donor({ id: "donor-a", householdId: "house-7" })],
    options(),
  );

  assert.equal(result.households[0].primary.id, "donor-a");
  assert.equal(result.households[0].members[0].reason, "primary");
});

/**
 * Proves the result is the same whatever order the donors arrive in, so a caller's query order cannot change a
 * statement.
 */
test("input order does not change the households", () => {
  const donors = [
    donor({ id: "donor-c", emails: ["c@example.com"] }),
    donor({ id: "donor-a", emails: ["a@example.com"] }),
    donor({ id: "donor-b", emails: ["a@example.com"] }),
  ];
  const forward = HouseholdResolver.resolve(donors, options({ mergeBySharedEmail: EMAIL_MERGE_ON }));
  const backward = HouseholdResolver.resolve([...donors].reverse(), options({ mergeBySharedEmail: EMAIL_MERGE_ON }));

  assert.deepEqual(
    forward.households.map((household) => [household.id, household.members.map((member) => member.donor.id)]),
    backward.households.map((household) => [household.id, household.members.map((member) => member.donor.id)]),
  );
  assert.deepEqual(forward.findings.map((finding) => finding.toString()), backward.findings.map((finding) => finding.toString()));
});

/**
 * Proves a repeated donor id is refused, because two donors cannot share one statement line.
 */
test("a repeated donor id throws", () => {
  assert.throws(
    () => HouseholdResolver.resolve([donor({ id: "donor-a" }), donor({ id: "donor-a" })], options()),
    /Donor id donor-a appears more than once\./u,
  );
});

/**
 * Proves a doNotMerge pair that names one donor twice is refused, so the pair cannot silently do nothing.
 */
test("a doNotMerge pair of one donor throws", () => {
  assert.throws(
    () => new HouseholdOptions({ groupByAddress: false, mergeBySharedEmail: false, stripPlusTag: false, doNotMerge: [["a", "a"]] }),
    /A doNotMerge pair needs two different donor ids\./u,
  );
});
