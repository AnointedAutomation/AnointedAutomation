// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { ReceiptFinding } from "./models.js";

/**
 * Why a donor belongs to a {@link Household}. The value is reported per member so staff can see what joined a
 * household, and each donor keeps the reason of the first pass that joined it. `none` is the undetermined value and a
 * member never reports it.
 */
export const HouseholdJoinReason = Object.freeze({
  None: "none",
  Primary: "primary",
  HouseholdId: "householdId",
  SharedEmail: "sharedEmail",
  AddressAndFamilyName: "addressAndFamilyName",
});

/** The reason a join happened, in the words the resolver reports. */
const REASON_TEXT = Object.freeze({
  [HouseholdJoinReason.Primary]: "primary",
  [HouseholdJoinReason.HouseholdId]: "householdId",
  [HouseholdJoinReason.SharedEmail]: "sharedEmail",
  [HouseholdJoinReason.AddressAndFamilyName]: "addressAndFamilyName",
});

/**
 * The rules the household resolver applies: which donors may be grouped and which pairs must stay apart. Every
 * setting is a required constructor argument, so no grouping happens by accident.
 */
export class HouseholdOptions {
  /**
   * @param {{
   *   groupByAddress: boolean,
   *   mergeBySharedEmail: boolean,
   *   stripPlusTag: boolean,
   *   doNotMerge: Array<[string, string]>,
   * }} fields The grouping rules.
   * @throws {TypeError} The pairs are missing, or a pair is missing an id or names one donor twice.
   */
  constructor(fields) {
    if (!Array.isArray(fields.doNotMerge)) {
      throw new TypeError("Household options need a doNotMerge list.");
    }

    const pairs = [];
    for (const pair of fields.doNotMerge) {
      if (!Array.isArray(pair) || pair.length !== 2
        || typeof pair[0] !== "string" || typeof pair[1] !== "string"
        || pair[0].trim() === "" || pair[1].trim() === "") {
        throw new TypeError("A doNotMerge pair needs two donor ids.");
      }
      if (pair[0] === pair[1]) {
        throw new TypeError("A doNotMerge pair needs two different donor ids.");
      }
      pairs.push(Object.freeze([pair[0], pair[1]]));
    }

    this.groupByAddress = fields.groupByAddress;
    this.mergeBySharedEmail = fields.mergeBySharedEmail;
    this.stripPlusTag = fields.stripPlusTag;
    this.doNotMerge = Object.freeze(pairs);
    Object.freeze(this);
  }
}

/**
 * One donor in a {@link Household} together with the reason the resolver joined it.
 */
export class HouseholdMember {
  /**
   * @param {{ donor: import("./models.js").Donor, reason: string }} fields The donor and the reason.
   * @throws {TypeError} The reason is not determined.
   */
  constructor(fields) {
    if (!Object.hasOwn(REASON_TEXT, fields.reason)) {
      throw new TypeError("A household member needs a join reason.");
    }

    this.donor = fields.donor;
    this.reason = fields.reason;
    Object.freeze(this);
  }
}

/**
 * Donors the resolver treats as one statement recipient: a stable id, the primary donor and every member with the
 * reason it was joined. The primary donor is the ordinal-smallest donor id in the household.
 */
export class Household {
  /**
   * @param {{
   *   id: string,
   *   primary: import("./models.js").Donor,
   *   members: HouseholdMember[],
   * }} fields The household.
   * @throws {TypeError} The id is missing, or the member list is empty.
   */
  constructor(fields) {
    if (typeof fields.id !== "string" || fields.id.trim() === "") {
      throw new TypeError("Household id is required.");
    }
    if (!Array.isArray(fields.members) || fields.members.length === 0) {
      throw new TypeError("A household needs at least one member.");
    }

    this.id = fields.id;
    this.primary = fields.primary;
    this.members = Object.freeze([...fields.members]);
    Object.freeze(this);
  }
}

/**
 * What {@link HouseholdResolver.resolve} found: the households in primary donor order and the findings staff should
 * review, such as a merge by shared email.
 */
export class HouseholdResult {
  /**
   * @param {{ households: Household[], findings: ReceiptFinding[] }} fields The result.
   */
  constructor(fields) {
    this.households = Object.freeze([...fields.households]);
    this.findings = Object.freeze([...fields.findings]);
    Object.freeze(this);
  }
}

const WHITESPACE = /\s+/g;

/**
 * Groups donors into {@link Household}s so a family or a shared email receives one statement instead of several.
 * Grouping runs in a fixed order over donor ids sorted ordinally: an explicit household id first, then a shared email
 * when `mergeBySharedEmail` is on, then an identical normalized postal address plus the same family name when
 * `groupByAddress` is on. A name alone never merges donors, and `doNotMerge` pairs are always kept apart.
 */
export const HouseholdResolver = Object.freeze({
  /**
   * Groups the donors without changing them. The result is deterministic: the same donors and options produce the
   * same households, members and findings in the same order, whatever order the input arrives in.
   *
   * @param {import("./models.js").Donor[]} donors The donors to group.
   * @param {HouseholdOptions} options The grouping rules.
   * @returns {HouseholdResult} The households and the findings staff should review.
   * @throws {TypeError} A donor is null, or a donor id repeats.
   */
  resolve(donors, options) {
    if (!Array.isArray(donors)) {
      throw new TypeError("HouseholdResolver.resolve needs a list of donors.");
    }
    if (!(options instanceof HouseholdOptions)) {
      throw new TypeError("HouseholdResolver.resolve needs household options.");
    }

    const ordered = [];
    for (const donor of donors) {
      if (donor === null || donor === undefined) {
        throw new TypeError("A donor must not be null.");
      }
      ordered.push(donor);
    }
    ordered.sort((left, right) => ordinal(left.id, right.id));

    const count = ordered.length;
    const indexById = new Map();
    for (let i = 0; i < count; i += 1) {
      if (indexById.has(ordered[i].id)) {
        throw new TypeError(`Donor id ${ordered[i].id} appears more than once.`);
      }
      indexById.set(ordered[i].id, i);
    }

    const parent = ordered.map((_, i) => i);
    const reasons = new Array(count).fill(HouseholdJoinReason.None);
    const blockedPairs = buildBlockedPairs(options.doNotMerge, indexById);
    const blockedPairsReported = new Set();
    const findings = [];
    const emailJoins = [];

    const find = (index) => {
      let root = index;
      while (parent[root] !== root) {
        root = parent[root];
      }
      let walk = index;
      while (parent[walk] !== walk) {
        const next = parent[walk];
        parent[walk] = root;
        walk = next;
      }
      return root;
    };

    const blockedPairFor = (leftRoot, rightRoot) => {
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

      const blocked = blockedPairFor(firstRoot, joiningRoot);
      if (blocked !== null) {
        const key = blocked.join("|");
        if (!blockedPairsReported.has(key)) {
          blockedPairsReported.add(key);
          findings.push(new ReceiptFinding({
            code: "household.do-not-merge-honored",
            severity: "info",
            message: `Donors ${ordered[blocked[0]].id} and ${ordered[blocked[1]].id} were kept in separate households because doNotMerge lists them.`,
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
    for (let i = 0; i < count; i += 1) {
      const householdId = ordered[i].householdId;
      if (householdId === null || householdId === undefined || householdId.trim() === "") {
        continue;
      }
      if (!firstByHouseholdId.has(householdId)) {
        firstByHouseholdId.set(householdId, i);
        continue;
      }
      join(firstByHouseholdId.get(householdId), i, HouseholdJoinReason.HouseholdId);
    }

    if (options.mergeBySharedEmail) {
      const firstByEmail = new Map();
      for (let i = 0; i < count; i += 1) {
        for (const email of ordered[i].emails) {
          const normalized = normalizeEmail(email, options.stripPlusTag);
          if (normalized.length === 0) {
            continue;
          }
          if (!firstByEmail.has(normalized)) {
            firstByEmail.set(normalized, i);
            continue;
          }
          const first = firstByEmail.get(normalized);
          if (join(first, i, HouseholdJoinReason.SharedEmail)) {
            emailJoins.push({ first, joining: i, email: normalized });
          }
        }
      }
    }

    if (options.groupByAddress) {
      const firstByAddress = new Map();
      for (let i = 0; i < count; i += 1) {
        const address = normalizeAddress(ordered[i].address);
        if (address === null) {
          continue;
        }
        const key = `${address}|${normalizeFamilyName(ordered[i].familyName)}`;
        if (!firstByAddress.has(key)) {
          firstByAddress.set(key, i);
          continue;
        }
        join(firstByAddress.get(key), i, HouseholdJoinReason.AddressAndFamilyName);
      }
    }

    const finalRoot = ordered.map((_, i) => find(i));
    const idByRoot = new Map();
    for (let i = 0; i < count; i += 1) {
      if (finalRoot[i] !== i) {
        continue;
      }
      const explicitId = ordered[i].householdId;
      idByRoot.set(i, explicitId === null || explicitId === undefined || explicitId.trim() === ""
        ? `hh-${ordered[i].id}`
        : explicitId);
    }

    const membersByRoot = new Map();
    for (let i = 0; i < count; i += 1) {
      const root = finalRoot[i];
      const reason = root === i ? HouseholdJoinReason.Primary : reasons[i];
      if (!membersByRoot.has(root)) {
        membersByRoot.set(root, []);
      }
      membersByRoot.get(root).push(new HouseholdMember({ donor: ordered[i], reason }));
    }

    const households = [];
    for (let i = 0; i < count; i += 1) {
      if (finalRoot[i] !== i) {
        continue;
      }
      households.push(new Household({
        id: idByRoot.get(i),
        primary: ordered[i],
        members: membersByRoot.get(i),
      }));
    }
    households.sort((left, right) => ordinal(left.primary.id, right.primary.id));

    for (const emailJoin of emailJoins) {
      findings.push(new ReceiptFinding({
        code: "household.shared-email",
        severity: "warning",
        message: `Donors ${ordered[emailJoin.first].id} and ${ordered[emailJoin.joining].id} share the email ${emailJoin.email}; review the household.`,
        subjectId: idByRoot.get(finalRoot[emailJoin.joining]),
      }));
    }

    findings.sort(compareFindings);
    return new HouseholdResult({ households, findings });
  },
});

/**
 * Compares two strings by UTF-16 code unit, which is what `CompareOrdinal` does in the .NET package.
 *
 * @param {string} left The first string.
 * @param {string} right The second string.
 * @returns {number} A negative, zero or positive number.
 */
function ordinal(left, right) {
  if (left === right) {
    return 0;
  }
  return left < right ? -1 : 1;
}

/**
 * Orders findings by code, then subject, then message.
 *
 * @param {ReceiptFinding} left The first finding.
 * @param {ReceiptFinding} right The second finding.
 * @returns {number} A negative, zero or positive number.
 */
function compareFindings(left, right) {
  const byCode = ordinal(left.code, right.code);
  if (byCode !== 0) {
    return byCode;
  }
  const bySubject = ordinal(left.subjectId ?? "", right.subjectId ?? "");
  if (bySubject !== 0) {
    return bySubject;
  }
  return ordinal(left.message, right.message);
}

/**
 * Keeps the pairs of the options whose donors are both present, as index pairs in ascending order.
 *
 * @param {Array<[string, string]>} pairs The doNotMerge pairs.
 * @param {Map<string, number>} indexById The donor index of each id.
 * @returns {Array<[number, number]>} The blocked pairs.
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
 * Trims and lower-cases an email address and, when asked, removes a plus tag from its local part.
 *
 * @param {string} email The address.
 * @param {boolean} stripPlusTag True to ignore the plus tag.
 * @returns {string} The key two addresses are compared by.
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
  const plus = normalized.indexOf("+", 0);
  if (plus < 0 || plus > at) {
    return normalized;
  }

  return `${normalized.slice(0, plus)}${normalized.slice(at)}`;
}

/**
 * Normalizes one address part: trimmed, whitespace collapsed and upper-cased.
 *
 * @param {string | null | undefined} value The part.
 * @returns {string} The key.
 */
function normalizeAddressPart(value) {
  if (value === null || value === undefined || value.trim() === "") {
    return "";
  }
  return value.trim().replace(WHITESPACE, " ").toUpperCase();
}

/**
 * The address as a comparison key, or null when every part is empty.
 *
 * @param {import("./models.js").PostalAddress} address The address.
 * @returns {string | null} The key.
 */
function normalizeAddress(address) {
  const parts = [
    address.line1,
    address.line2,
    address.city,
    address.region,
    address.postalCode,
    address.countryCode,
  ].map(normalizeAddressPart);

  if (parts.every((part) => part.length === 0)) {
    return null;
  }
  return parts.join("|");
}

/**
 * The family name as a comparison key.
 *
 * @param {string} familyName The family name.
 * @returns {string} The key.
 */
function normalizeFamilyName(familyName) {
  return familyName.trim().toUpperCase();
}
