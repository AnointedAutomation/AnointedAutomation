// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { ReceiptFinding, ReceiptSeverity } from "./models.js";

/** Why a donor belongs to a household. "none" is the undetermined value and a member never reports it. */
export const HouseholdJoinReason = Object.freeze({
  None: "none",
  Primary: "primary",
  HouseholdId: "householdId",
  SharedEmail: "sharedEmail",
  AddressAndFamilyName: "addressAndFamilyName",
});

/**
 * One donor in a household together with the reason the resolver joined it.
 */
export class HouseholdMember {
  /**
   * @param {{ donor: import("./models.js").Donor, reason: string }} fields
   */
  constructor(fields) {
    if (fields.donor === null || fields.donor === undefined) {
      throw new TypeError("A household member needs a donor.");
    }
    if (fields.reason === HouseholdJoinReason.None) {
      throw new TypeError("A household member needs a join reason.");
    }
    this.donor = fields.donor;
    this.reason = fields.reason;
  }
}

/**
 * Donors the resolver treats as one statement recipient: a stable id, the primary donor and every member.
 */
export class Household {
  #members;

  /**
   * @param {{ id: string, primary: import("./models.js").Donor, members: HouseholdMember[] }} fields
   */
  constructor(fields) {
    if (fields.primary === null || fields.primary === undefined) {
      throw new TypeError("A household needs a primary donor.");
    }
    if (!Array.isArray(fields.members) || fields.members.length === 0) {
      throw new TypeError("A household needs at least one member.");
    }
    if (typeof fields.id !== "string" || fields.id.trim() === "") {
      throw new TypeError("Household id is required.");
    }
    this.id = fields.id;
    this.primary = fields.primary;
    this.#members = fields.members.slice();
  }

  /**
   * @returns {HouseholdMember[]} Every member, sorted by donor id.
   */
  get members() {
    return this.#members.slice();
  }
}

/**
 * The rules HouseholdResolver applies. Every setting is required, so no grouping happens by accident.
 */
export class HouseholdOptions {
  /**
   * @param {{ groupByAddress: boolean, mergeBySharedEmail: boolean, stripPlusTag: boolean, doNotMerge: Array<[string, string]> }} fields
   */
  constructor(fields) {
    if (!Array.isArray(fields.doNotMerge)) {
      throw new TypeError("HouseholdOptions doNotMerge is required.");
    }
    for (const pair of fields.doNotMerge) {
      if (!Array.isArray(pair) || pair.length !== 2
        || typeof pair[0] !== "string" || pair[0].trim() === ""
        || typeof pair[1] !== "string" || pair[1].trim() === "") {
        throw new TypeError("A doNotMerge pair needs two donor ids.");
      }
      if (pair[0] === pair[1]) {
        throw new TypeError("A doNotMerge pair needs two different donor ids.");
      }
    }
    this.groupByAddress = fields.groupByAddress;
    this.mergeBySharedEmail = fields.mergeBySharedEmail;
    this.stripPlusTag = fields.stripPlusTag;
    this.doNotMerge = fields.doNotMerge.map((pair) => [pair[0], pair[1]]);
  }
}

/**
 * What HouseholdResolver.resolve found: the households in primary donor order and the findings to review.
 */
export class HouseholdResult {
  #households;
  #findings;

  /**
   * @param {{ households: Household[], findings: ReceiptFinding[] }} fields
   */
  constructor(fields) {
    this.#households = fields.households.slice();
    this.#findings = fields.findings.slice();
  }

  /**
   * @returns {Household[]} The households, sorted by primary donor id.
   */
  get households() {
    return this.#households.slice();
  }

  /**
   * @returns {ReceiptFinding[]} The findings, in stable order.
   */
  get findings() {
    return this.#findings.slice();
  }
}

/**
 * Groups donors so a family or a shared email receives one statement instead of several, matching
 * AnointedAutomation.DonationReceipts.HouseholdResolver. Grouping runs over donor ids sorted ordinally: an explicit
 * household id first, then a shared email, then the same normalized address plus family name. A name alone never
 * merges donors, and a doNotMerge pair is always kept apart.
 */
export const HouseholdResolver = Object.freeze({
  /**
   * @param {import("./models.js").Donor[]} donors The donors to group.
   * @param {HouseholdOptions} options The grouping rules.
   * @returns {HouseholdResult} The households and the findings staff should review.
   */
  resolve(donors, options) {
    if (!Array.isArray(donors)) {
      throw new TypeError("HouseholdResolver needs the donors.");
    }
    if (options === null || options === undefined) {
      throw new TypeError("HouseholdResolver needs the options.");
    }
    for (const donor of donors) {
      if (donor === null || donor === undefined) {
        throw new TypeError("A donor must not be null.");
      }
    }

    const ordered = donors.slice().sort((left, right) => compareText(left.id, right.id));
    const indexById = new Map();
    ordered.forEach((donor, index) => {
      if (indexById.has(donor.id)) {
        throw new TypeError(`Donor id ${donor.id} appears more than once.`);
      }
      indexById.set(donor.id, index);
    });

    const count = ordered.length;
    const parent = ordered.map((donor, index) => index);
    const reasons = new Array(count).fill(HouseholdJoinReason.None);
    const blockedPairs = buildBlockedPairs(options.doNotMerge, indexById);
    const reportedPairs = new Set();
    const findings = [];
    const emailJoins = [];

    const find = (start) => {
      let root = start;
      while (parent[root] !== root) {
        root = parent[root];
      }
      let index = start;
      while (parent[index] !== index) {
        const next = parent[index];
        parent[index] = root;
        index = next;
      }
      return root;
    };

    const blockedFor = (leftRoot, rightRoot) => {
      for (const pair of blockedPairs) {
        const leftPairRoot = find(pair[0]);
        const rightPairRoot = find(pair[1]);
        if (leftPairRoot === rightPairRoot) {
          continue;
        }
        if ((leftPairRoot === leftRoot && rightPairRoot === rightRoot)
          || (leftPairRoot === rightRoot && rightPairRoot === leftRoot)) {
          return pair;
        }
      }
      return null;
    };

    const join = (first, joining, reason) => {
      const firstRoot = find(first);
      const joiningRoot = find(joining);
      if (firstRoot === joiningRoot) {
        return false;
      }
      const pair = blockedFor(firstRoot, joiningRoot);
      if (pair !== null) {
        const key = `${pair[0]}|${pair[1]}`;
        if (!reportedPairs.has(key)) {
          reportedPairs.add(key);
          findings.push(new ReceiptFinding({
            code: "household.do-not-merge-honored",
            severity: ReceiptSeverity.Info,
            message: `Donors ${ordered[pair[0]].id} and ${ordered[pair[1]].id} were kept in separate households because doNotMerge lists them.`,
            subjectId: null,
          }));
        }
        return false;
      }
      const root = firstRoot < joiningRoot ? firstRoot : joiningRoot;
      const child = firstRoot < joiningRoot ? joiningRoot : firstRoot;
      parent[child] = root;
      if (reasons[first] === HouseholdJoinReason.None) {
        reasons[first] = reason;
      }
      if (reasons[joining] === HouseholdJoinReason.None) {
        reasons[joining] = reason;
      }
      return true;
    };

    const firstByHouseholdId = new Map();
    ordered.forEach((donor, index) => {
      if (donor.householdId === null || donor.householdId === undefined || donor.householdId.trim() === "") {
        return;
      }
      if (!firstByHouseholdId.has(donor.householdId)) {
        firstByHouseholdId.set(donor.householdId, index);
        return;
      }
      join(firstByHouseholdId.get(donor.householdId), index, HouseholdJoinReason.HouseholdId);
    });

    if (options.mergeBySharedEmail) {
      const firstByEmail = new Map();
      ordered.forEach((donor, index) => {
        for (const raw of donor.emails) {
          const email = normalizeEmail(raw, options.stripPlusTag);
          if (email === "") {
            continue;
          }
          if (!firstByEmail.has(email)) {
            firstByEmail.set(email, index);
            continue;
          }
          const first = firstByEmail.get(email);
          if (join(first, index, HouseholdJoinReason.SharedEmail)) {
            emailJoins.push({ first, joining: index, email });
          }
        }
      });
    }

    if (options.groupByAddress) {
      const firstByAddress = new Map();
      ordered.forEach((donor, index) => {
        const address = normalizeAddress(donor.address);
        if (address === null) {
          return;
        }
        const key = `${address}|${donor.familyName.trim().toUpperCase()}`;
        if (!firstByAddress.has(key)) {
          firstByAddress.set(key, index);
          return;
        }
        join(firstByAddress.get(key), index, HouseholdJoinReason.AddressAndFamilyName);
      });
    }

    const finalRoot = ordered.map((donor, index) => find(index));
    const idByRoot = new Map();
    ordered.forEach((donor, index) => {
      if (finalRoot[index] !== index) {
        return;
      }
      const explicitId = donor.householdId;
      const id = explicitId === null || explicitId === undefined || explicitId.trim() === ""
        ? `hh-${donor.id}`
        : explicitId;
      idByRoot.set(index, id);
    });

    const membersByRoot = new Map();
    ordered.forEach((donor, index) => {
      const root = finalRoot[index];
      const reason = root === index ? HouseholdJoinReason.Primary : reasons[index];
      if (!membersByRoot.has(root)) {
        membersByRoot.set(root, []);
      }
      membersByRoot.get(root).push(new HouseholdMember({ donor, reason }));
    });

    const households = [];
    ordered.forEach((donor, index) => {
      if (finalRoot[index] !== index) {
        return;
      }
      households.push(new Household({
        id: idByRoot.get(index),
        primary: donor,
        members: membersByRoot.get(index),
      }));
    });
    households.sort((left, right) => compareText(left.primary.id, right.primary.id));

    for (const entry of emailJoins) {
      findings.push(new ReceiptFinding({
        code: "household.shared-email",
        severity: ReceiptSeverity.Warning,
        message: `Donors ${ordered[entry.first].id} and ${ordered[entry.joining].id} share the email ${entry.email}; review the household.`,
        subjectId: idByRoot.get(finalRoot[entry.joining]),
      }));
    }

    findings.sort((left, right) => {
      const byCode = compareText(left.code, right.code);
      if (byCode !== 0) {
        return byCode;
      }
      const leftSubject = left.subjectId === null || left.subjectId === undefined ? "" : left.subjectId;
      const rightSubject = right.subjectId === null || right.subjectId === undefined ? "" : right.subjectId;
      const bySubject = compareText(leftSubject, rightSubject);
      if (bySubject !== 0) {
        return bySubject;
      }
      return compareText(left.message, right.message);
    });

    return new HouseholdResult({ households, findings });
  },
});

/**
 * @param {string} left
 * @param {string} right
 * @returns {number}
 */
function compareText(left, right) {
  return left < right ? -1 : left > right ? 1 : 0;
}

/**
 * @param {Array<[string, string]>} pairs
 * @param {Map<string, number>} indexById
 * @returns {Array<[number, number]>}
 */
function buildBlockedPairs(pairs, indexById) {
  const blocked = [];
  for (const pair of pairs) {
    if (!indexById.has(pair[0]) || !indexById.has(pair[1])) {
      continue;
    }
    const left = indexById.get(pair[0]);
    const right = indexById.get(pair[1]);
    blocked.push(left < right ? [left, right] : [right, left]);
  }
  return blocked;
}

/**
 * @param {string} email
 * @param {boolean} stripPlusTag
 * @returns {string}
 */
function normalizeEmail(email, stripPlusTag) {
  const normalized = email.trim().toLowerCase();
  if (!stripPlusTag) {
    return normalized;
  }
  const at = normalized.indexOf("@");
  if (at < 0) {
    return normalized;
  }
  const plus = normalized.indexOf("+");
  if (plus < 0 || plus > at) {
    return normalized;
  }
  return `${normalized.slice(0, plus)}${normalized.slice(at)}`;
}

/**
 * @param {string | null | undefined} value
 * @returns {string}
 */
function normalizeAddressPart(value) {
  if (value === null || value === undefined || value.trim() === "") {
    return "";
  }
  return value.trim().replaceAll(/\s+/g, " ").toUpperCase();
}

/**
 * @param {import("./models.js").PostalAddress} address
 * @returns {string | null}
 */
function normalizeAddress(address) {
  const parts = [
    normalizeAddressPart(address.line1),
    normalizeAddressPart(address.line2),
    normalizeAddressPart(address.city),
    normalizeAddressPart(address.region),
    normalizeAddressPart(address.postalCode),
    normalizeAddressPart(address.countryCode),
  ];
  if (parts.every((part) => part === "")) {
    return null;
  }
  return parts.join("|");
}
