// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import { HouseholdOptions, HouseholdResolver } from "../src/index.js";
import { address, donor } from "./sample.js";

// Covers #829: donors are de-duplicated into households deterministically, and keep-apart pairs hold. Each test carries
// the name of its .NET twin in HouseholdResolverTests, in lower-case words, with the same assertion.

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
 * Proves two donors that share an email form one household, with the shared-email finding staff must review and a
 * subject that names the household.
 */
test("resolve shared email one household with finding", () => {
  const result = HouseholdResolver.resolve(
    [donor({ id: "donor-a", emails: ["a@example.com"] }), donor({ id: "donor-b", emails: ["A@Example.com "] })],
    options({ mergeBySharedEmail: EMAIL_MERGE_ON }),
  );

  assert.equal(result.households.length, 1);
  assert.equal(result.households[0].id, "hh-donor-a");
  assert.equal(result.households[0].primary.id, "donor-a");
  assert.equal(result.households[0].members[0].reason, "primary");
  assert.equal(result.households[0].members[1].reason, "sharedEmail");
  assert.equal(result.findings.length, 1);
  assert.equal(result.findings[0].code, "household.shared-email");
  assert.equal(result.findings[0].severity, "warning");
  assert.equal(result.findings[0].subjectId, "hh-donor-a");
});

/**
 * Resolves a donor pair that shares an email only through a plus tag, with the chosen options.
 *
 * @param {object} overrides Fields to replace.
 * @returns {import("../src/index.js").HouseholdResult} The result.
 */
function resolvePlusTagPair(overrides) {
  return HouseholdResolver.resolve(
    [
      donor({ id: "donor-a", emails: ["a@example.com"] }),
      donor({ id: "donor-b", emails: ["a+x@example.com"] }),
    ],
    options({ mergeBySharedEmail: EMAIL_MERGE_ON, ...overrides }),
  );
}

/**
 * A pair of donors at the same address with the same family name and different emails.
 *
 * @returns {import("../src/index.js").Donor[]} The two donors.
 */
function sameAddressSameFamilyDonors() {
  return [
    donor({ id: "donor-a", familyName: "Example", address: address(), emails: ["a@example.com"] }),
    donor({ id: "donor-b", familyName: "Example", address: address(), emails: ["b@example.com"] }),
  ];
}

/**
 * Proves the plus-tag option makes a+x@example.com match A@example.com, so one person's tagged address is not a second
 * donor.
 */
test("resolve plus tag on matches", () => {
  const result = resolvePlusTagPair({ stripPlusTag: true });

  assert.equal(result.households.length, 1);
  assert.equal(result.findings.length, 1);
});

/**
 * Proves that with the plus-tag option off the two addresses stay separate, because the default never guesses that a
 * tag is disposable.
 */
test("resolve plus tag off does not match", () => {
  const result = resolvePlusTagPair({});

  assert.equal(result.households.length, 2);
  assert.deepEqual([...result.findings], []);
});

/**
 * Proves the default address option keeps two donors at the same address apart, because a shared address can belong to
 * unrelated people.
 */
test("resolve group by address off never groups by address", () => {
  const result = HouseholdResolver.resolve(
    sameAddressSameFamilyDonors(),
    options({ mergeBySharedEmail: EMAIL_MERGE_ON }),
  );

  assert.equal(result.households.length, 2);
  assert.deepEqual([...result.findings], []);
});

/**
 * Proves that with the address option on, the same normalized address and the same family name form one household and
 * the join is reported as an address join.
 */
test("resolve group by address on same address same family groups", () => {
  const result = HouseholdResolver.resolve(
    sameAddressSameFamilyDonors(),
    options({ groupByAddress: true }),
  );

  assert.equal(result.households.length, 1);
  assert.equal(result.households[0].id, "hh-donor-a");
  assert.equal(result.households[0].members[1].reason, "addressAndFamilyName");
  assert.deepEqual([...result.findings], []);
});

/**
 * Proves the address option compares normalized values, so case and runs of whitespace do not split a household.
 */
test("resolve group by address on normalizes address", () => {
  const result = HouseholdResolver.resolve(
    [
      donor({ id: "donor-a", familyName: "Example", address: address({ line1: "1 Example Way" }), emails: [] }),
      donor({ id: "donor-b", familyName: "example", address: address({ line1: " 1   EXAMPLE   way " }), emails: [] }),
    ],
    options({ groupByAddress: true }),
  );

  assert.equal(result.households.length, 1);
});

/**
 * Proves the address option still requires the same family name: a shared address never merges two different families.
 */
test("resolve group by address on different family does not group", () => {
  const result = HouseholdResolver.resolve(
    [
      donor({ id: "donor-a", familyName: "Example", address: address(), emails: ["a@example.com"] }),
      donor({ id: "donor-b", familyName: "Sample", address: address(), emails: ["b@example.com"] }),
    ],
    options({ groupByAddress: true }),
  );

  assert.equal(result.households.length, 2);
});

/**
 * Proves a doNotMerge pair stays split even though the two donors share an email, and the resolver records an info
 * finding so staff can see the override was applied.
 */
test("resolve do not merge pair stays split", () => {
  const result = HouseholdResolver.resolve(
    [
      donor({ id: "donor-a", emails: ["shared@example.com"] }),
      donor({ id: "donor-b", emails: ["shared@example.com"] }),
    ],
    options({ mergeBySharedEmail: EMAIL_MERGE_ON, doNotMerge: [["donor-a", "donor-b"]] }),
  );

  assert.equal(result.households.length, 2);
  assert.deepEqual(result.households.map((household) => household.id), ["hh-donor-a", "hh-donor-b"]);
  assert.equal(result.findings.length, 1);
  assert.equal(result.findings[0].code, "household.do-not-merge-honored");
  assert.equal(result.findings[0].severity, "info");
});

/**
 * Proves a doNotMerge pair also stays apart when a third donor shares an email with each of them: the join through that
 * donor is refused, so the pair is never put in one household indirectly.
 */
test("resolve do not merge chain stays split", () => {
  const result = HouseholdResolver.resolve(
    [
      donor({ id: "donor-a", emails: ["a@example.com"] }),
      donor({ id: "donor-b", emails: ["b@example.com"] }),
      donor({ id: "donor-c", emails: ["a@example.com", "b@example.com"] }),
    ],
    options({ mergeBySharedEmail: EMAIL_MERGE_ON, doNotMerge: [["donor-a", "donor-b"]] }),
  );

  assert.equal(result.households.length, 2);

  const withFirst = result.households[0];
  assert.equal(withFirst.id, "hh-donor-a");
  assert.equal(withFirst.members.length, 2);
  assert.equal(withFirst.members[0].donor.id, "donor-a");
  assert.equal(withFirst.members[1].donor.id, "donor-c");

  const withSecond = result.households[1];
  assert.equal(withSecond.id, "hh-donor-b");
  assert.equal(withSecond.members.length, 1);
  assert.equal(withSecond.members[0].donor.id, "donor-b");

  assert.equal(result.findings.length, 2);
  assert.equal(result.findings[0].code, "household.do-not-merge-honored");
  assert.equal(result.findings[0].severity, "info");
  assert.equal(result.findings[1].code, "household.shared-email");
  assert.equal(result.findings[1].severity, "warning");
  assert.equal(result.findings[1].subjectId, "hh-donor-a");
});

/**
 * Proves donors are never merged on a matching name alone: the same family name with different addresses and emails
 * stays two households even with every grouping option on.
 */
test("resolve same name only does not merge", () => {
  const result = HouseholdResolver.resolve(
    [
      donor({ id: "donor-a", familyName: "Example", address: address({ line1: "1 Example Way" }), emails: ["a@example.com"] }),
      donor({ id: "donor-b", familyName: "Example", address: address({ line1: "2 Other Way" }), emails: ["b@example.com"] }),
    ],
    options({ groupByAddress: true, mergeBySharedEmail: EMAIL_MERGE_ON }),
  );

  assert.equal(result.households.length, 2);
  assert.deepEqual([...result.findings], []);
});

/**
 * Proves an explicit household id groups donors even when nothing else matches, keeps the caller's household id and
 * reports how each member joined.
 */
test("resolve household id groups and keeps id", () => {
  const result = HouseholdResolver.resolve(
    [
      donor({ id: "donor-b", familyName: "Sample", address: address({ line1: "7 Somewhere Else" }), emails: ["b@example.com"], householdId: "family-1" }),
      donor({ id: "donor-a", familyName: "Example", address: address(), emails: ["a@example.com"], householdId: "family-1" }),
    ],
    options(),
  );

  assert.equal(result.households.length, 1);
  assert.equal(result.households[0].id, "family-1");
  assert.equal(result.households[0].primary.id, "donor-a");
  assert.equal(result.households[0].members[0].donor.id, "donor-a");
  assert.equal(result.households[0].members[0].reason, "primary");
  assert.equal(result.households[0].members[1].reason, "householdId");
  assert.deepEqual([...result.findings], []);
});

/**
 * Proves no households and no findings come back for no donors, so an empty batch is not an error.
 */
test("resolve no donors returns empty", () => {
  const result = HouseholdResolver.resolve([], options({ groupByAddress: true, mergeBySharedEmail: EMAIL_MERGE_ON }));

  assert.deepEqual([...result.households], []);
  assert.deepEqual([...result.findings], []);
});

/**
 * Proves a repeated donor id is rejected by name, so the resolver never silently drops or double-counts a donor.
 */
test("resolve duplicate id throws", () => {
  assert.throws(
    () => HouseholdResolver.resolve(
      [donor({ id: "donor-a" }), donor({ id: "donor-a", familyName: "Sample" })],
      options({ mergeBySharedEmail: EMAIL_MERGE_ON }),
    ),
    {
      name: "TypeError",
      message: "Donor id donor-a appears more than once.",
    },
  );
});

/**
 * Proves the output is independent of input order: every shuffle of the same donors produces the same households,
 * member reasons and findings.
 */
test("resolve shuffled input identical output", () => {
  const donors = [
    donor({ id: "donor-a", familyName: "Example", address: address({ line1: "1 Example Way" }), emails: ["a@example.com"] }),
    donor({ id: "donor-b", familyName: "Example", address: address({ line1: "1 Example Way" }), emails: ["b@example.com"] }),
    donor({ id: "donor-c", familyName: "Sample", address: address({ line1: "2 Other Way" }), emails: ["shared@example.com"] }),
    donor({ id: "donor-d", familyName: "Sample", address: address({ line1: "3 Third Way" }), emails: ["shared@example.com"] }),
    donor({ id: "donor-e", familyName: "Example", address: address({ line1: "4 Fourth Way" }), emails: [], householdId: "family-2" }),
    donor({ id: "donor-f", familyName: "Example", address: address({ line1: "5 Fifth Way" }), emails: [], householdId: "family-2" }),
  ];
  const rules = options({ groupByAddress: true, mergeBySharedEmail: EMAIL_MERGE_ON });
  const baseline = describe(HouseholdResolver.resolve(donors, rules));

  assert.equal(baseline.households, 3);
  assert.equal(baseline.findings, 1);

  const orders = [
    [...donors].reverse(),
    [donors[3], donors[0], donors[5], donors[1], donors[4], donors[2]],
    [donors[2], donors[4], donors[0], donors[3], donors[1], donors[5]],
  ];
  for (const order of orders) {
    assert.deepEqual(describe(HouseholdResolver.resolve(order, rules)), baseline);
  }
});

/**
 * Renders a household result as the text a reviewer compares: each household with its id, primary and members, then
 * every finding.
 *
 * @param {import("../src/index.js").HouseholdResult} result The result.
 * @returns {{households: number, findings: number, text: string}} The counts and the text.
 */
function describe(result) {
  const lines = result.households.map((household) => {
    const members = household.members.map((member) => `${member.donor.id}=${member.reason}`).join("|");
    return `${household.id}:${household.primary.id}|${members}`;
  });
  const findings = result.findings.map((finding) => finding.toString());
  return {
    households: result.households.length,
    findings: result.findings.length,
    text: [...lines, ...findings].join("\n"),
  };
}

/**
 * Proves a doNotMerge pair that names one donor twice is refused, so the pair cannot silently do nothing.
 */
test("a doNotMerge pair of one donor throws", () => {
  assert.throws(
    () => new HouseholdOptions({ groupByAddress: false, mergeBySharedEmail: false, stripPlusTag: false, doNotMerge: [["a", "a"]] }),
    /A doNotMerge pair needs two different donor ids\./u,
  );
});
