// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { ReceiptFinding } from "./models.js";
import { compareFindings, ordinal } from "./ordering.js";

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
    const ordered = orderedDonors(donors, options);
    const state = createResolverState(ordered, options);
    joinByHouseholdId(state);
    joinBySharedEmail(state, options);
    joinByAddressAndFamilyName(state, options);
    return buildHouseholdResult(state);
  },
});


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
 * Validates input and returns donors sorted by id ordinally.
 *
 * @param {import("./models.js").Donor[]} donors The donors to group.
 * @param {HouseholdOptions} options The grouping rules.
 * @returns {import("./models.js").Donor[]} The sorted donors.
 */
function orderedDonors(donors, options) {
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
  return ordered;
}

/**
 * Builds the mutable state the resolver uses while grouping donors.
 *
 * @param {import("./models.js").Donor[]} ordered The sorted donors.
 * @param {HouseholdOptions} options The grouping rules.
 * @returns {{ordered: import("./models.js").Donor[], count: number, parent: number[], reasons: string[], blockedPairs: Array<[number, number]>, blockedPairsReported: Set<string>, findings: ReceiptFinding[], emailJoins: Array<{first:number, joining:number, email:string}>, find: (index:number)=>number, join: (first:number, joining:number, reason:string)=>boolean}} The state.
 */
function createResolverState(ordered, options) {
  const count = ordered.length;
  const indexById = indexDonorsById(ordered);
  const state = {
    ordered,
    count,
    parent: ordered.map((_, i) => i),
    reasons: new Array(count).fill(HouseholdJoinReason.None),
    blockedPairs: buildBlockedPairs(options.doNotMerge, indexById),
    blockedPairsReported: new Set(),
    findings: [],
    emailJoins: [],
  };
  state.find = (index) => findRoot(state.parent, index);
  state.join = (first, joining, reason) => joinDonors(state, first, joining, reason);
  return state;
}

/**
 * Indexes donors by id and rejects duplicates.
 *
 * @param {import("./models.js").Donor[]} ordered The sorted donors.
 * @returns {Map<string, number>} The donor index of each id.
 */
function indexDonorsById(ordered) {
  const indexById = new Map();
  for (let i = 0; i < ordered.length; i += 1) {
    if (indexById.has(ordered[i].id)) {
      throw new TypeError(`Donor id ${ordered[i].id} appears more than once.`);
    }
    indexById.set(ordered[i].id, i);
  }
  return indexById;
}

/**
 * Finds the root of one donor in the disjoint-set structure.
 *
 * @param {number[]} parent The parent links.
 * @param {number} index The donor index.
 * @returns {number} The root index.
 */
function findRoot(parent, index) {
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
}

/**
 * Finds a blocked pair that covers the two roots, if any.
 *
 * @param {{blockedPairs: Array<[number, number]>, find: (index:number)=>number}} state The resolver state.
 * @param {number} leftRoot A root index.
 * @param {number} rightRoot A root index.
 * @returns {[number, number] | null} The blocked pair.
 */
function blockedPairFor(state, leftRoot, rightRoot) {
  for (const pair of state.blockedPairs) {
    const leftPairRoot = state.find(pair[0]);
    const rightPairRoot = state.find(pair[1]);
    if (leftPairRoot === rightPairRoot) {
      continue;
    }
    if ((leftPairRoot === leftRoot && rightPairRoot === rightRoot)
      || (leftPairRoot === rightRoot && rightPairRoot === leftRoot)) {
      return pair;
    }
  }
  return null;
}

/**
 * Records a doNotMerge finding once for a blocked pair.
 *
 * @param {{ordered: import("./models.js").Donor[], blockedPairsReported: Set<string>, findings: ReceiptFinding[]}} state The resolver state.
 * @param {[number, number]} blocked The blocked pair.
 * @returns {void}
 */
function reportBlockedPair(state, blocked) {
  const key = blocked.join("|");
  if (state.blockedPairsReported.has(key)) {
    return;
  }
  state.blockedPairsReported.add(key);
  state.findings.push(new ReceiptFinding({
    code: "household.do-not-merge-honored",
    severity: "info",
    message: `Donors ${state.ordered[blocked[0]].id} and ${state.ordered[blocked[1]].id} were kept in separate households because doNotMerge lists them.`,
    subjectId: null,
  }));
}

/**
 * Joins two donors when no doNotMerge pair blocks them.
 *
 * @param {{ordered: import("./models.js").Donor[], parent: number[], reasons: string[], blockedPairsReported: Set<string>, findings: ReceiptFinding[], find: (index:number)=>number}} state The resolver state.
 * @param {number} first The earlier donor index.
 * @param {number} joining The donor being joined.
 * @param {string} reason The join reason.
 * @returns {boolean} True when the donors were joined.
 */
function joinDonors(state, first, joining, reason) {
  const firstRoot = state.find(first);
  const joiningRoot = state.find(joining);
  if (firstRoot === joiningRoot) {
    return false;
  }

  const blocked = blockedPairFor(state, firstRoot, joiningRoot);
  if (blocked !== null) {
    reportBlockedPair(state, blocked);
    return false;
  }

  const root = firstRoot < joiningRoot ? firstRoot : joiningRoot;
  const child = firstRoot < joiningRoot ? joiningRoot : firstRoot;
  state.parent[child] = root;
  if (state.reasons[first] === HouseholdJoinReason.None) {
    state.reasons[first] = reason;
  }
  if (state.reasons[joining] === HouseholdJoinReason.None) {
    state.reasons[joining] = reason;
  }
  return true;
}

/**
 * Joins donors that share an explicit household id.
 *
 * @param {{ordered: import("./models.js").Donor[], count: number, join: (first:number, joining:number, reason:string)=>boolean}} state The resolver state.
 * @returns {void}
 */
function joinByHouseholdId(state) {
  const firstByHouseholdId = new Map();
  for (let i = 0; i < state.count; i += 1) {
    const householdId = state.ordered[i].householdId;
    if (householdId === null || householdId === undefined || householdId.trim() === "") {
      continue;
    }
    if (!firstByHouseholdId.has(householdId)) {
      firstByHouseholdId.set(householdId, i);
      continue;
    }
    state.join(firstByHouseholdId.get(householdId), i, HouseholdJoinReason.HouseholdId);
  }
}

/**
 * Joins donors that share a normalized email address.
 *
 * @param {{ordered: import("./models.js").Donor[], count: number, join: (first:number, joining:number, reason:string)=>boolean, emailJoins: Array<{first:number, joining:number, email:string}>}} state The resolver state.
 * @param {HouseholdOptions} options The grouping rules.
 * @returns {void}
 */
function joinBySharedEmail(state, options) {
  if (!options.mergeBySharedEmail) {
    return;
  }
  const firstByEmail = new Map();
  for (let i = 0; i < state.count; i += 1) {
    for (const email of state.ordered[i].emails) {
      const normalized = normalizeEmail(email, options.stripPlusTag);
      if (normalized.length === 0) {
        continue;
      }
      if (!firstByEmail.has(normalized)) {
        firstByEmail.set(normalized, i);
        continue;
      }
      const first = firstByEmail.get(normalized);
      if (state.join(first, i, HouseholdJoinReason.SharedEmail)) {
        state.emailJoins.push({ first, joining: i, email: normalized });
      }
    }
  }
}

/**
 * Joins donors that share a normalized postal address and family name.
 *
 * @param {{ordered: import("./models.js").Donor[], count: number, join: (first:number, joining:number, reason:string)=>boolean}} state The resolver state.
 * @param {HouseholdOptions} options The grouping rules.
 * @returns {void}
 */
function joinByAddressAndFamilyName(state, options) {
  if (!options.groupByAddress) {
    return;
  }
  const firstByAddress = new Map();
  for (let i = 0; i < state.count; i += 1) {
    const address = normalizeAddress(state.ordered[i].address);
    if (address === null) {
      continue;
    }
    const key = `${address}|${normalizeFamilyName(state.ordered[i].familyName)}`;
    if (!firstByAddress.has(key)) {
      firstByAddress.set(key, i);
      continue;
    }
    state.join(firstByAddress.get(key), i, HouseholdJoinReason.AddressAndFamilyName);
  }
}

/**
 * Builds the final households and findings from the resolver state.
 *
 * @param {{ordered: import("./models.js").Donor[], count: number, parent: number[], reasons: string[], findings: ReceiptFinding[], emailJoins: Array<{first:number, joining:number, email:string}>, find: (index:number)=>number}} state The resolver state.
 * @returns {HouseholdResult} The households and findings.
 */
function buildHouseholdResult(state) {
  const finalRoot = state.ordered.map((_, i) => state.find(i));
  const idByRoot = householdIdsByRoot(state.ordered, finalRoot);
  const households = buildHouseholds(state.ordered, finalRoot, idByRoot, state.reasons);
  households.sort((left, right) => ordinal(left.primary.id, right.primary.id));
  addEmailJoinFindings(state, finalRoot, idByRoot);
  state.findings.sort(compareFindings);
  return new HouseholdResult({ households, findings: state.findings });
}

/**
 * Chooses the stable id for each household root.
 *
 * @param {import("./models.js").Donor[]} ordered The sorted donors.
 * @param {number[]} finalRoot The root index for each donor.
 * @returns {Map<number, string>} Household ids by root.
 */
function householdIdsByRoot(ordered, finalRoot) {
  const idByRoot = new Map();
  for (let i = 0; i < ordered.length; i += 1) {
    if (finalRoot[i] !== i) {
      continue;
    }
    const explicitId = ordered[i].householdId;
    idByRoot.set(i, explicitId === null || explicitId === undefined || explicitId.trim() === ""
      ? `hh-${ordered[i].id}`
      : explicitId);
  }
  return idByRoot;
}

/**
 * Builds household objects from the resolved roots.
 *
 * @param {import("./models.js").Donor[]} ordered The sorted donors.
 * @param {number[]} finalRoot The root index for each donor.
 * @param {Map<number, string>} idByRoot Household ids by root.
 * @param {string[]} reasons The join reason for each donor.
 * @returns {Household[]} The households in root order.
 */
function buildHouseholds(ordered, finalRoot, idByRoot, reasons) {
  const membersByRoot = new Map();
  for (let i = 0; i < ordered.length; i += 1) {
    const root = finalRoot[i];
    const reason = root === i ? HouseholdJoinReason.Primary : reasons[i];
    if (!membersByRoot.has(root)) {
      membersByRoot.set(root, []);
    }
    membersByRoot.get(root).push(new HouseholdMember({ donor: ordered[i], reason }));
  }

  const households = [];
  for (let i = 0; i < ordered.length; i += 1) {
    if (finalRoot[i] !== i) {
      continue;
    }
    households.push(new Household({
      id: idByRoot.get(i),
      primary: ordered[i],
      members: membersByRoot.get(i),
    }));
  }
  return households;
}

/**
 * Adds the review findings for email-based joins.
 *
 * @param {{ordered: import("./models.js").Donor[], findings: ReceiptFinding[], emailJoins: Array<{first:number, joining:number, email:string}>}} state The resolver state.
 * @param {number[]} finalRoot The root index for each donor.
 * @param {Map<number, string>} idByRoot Household ids by root.
 * @returns {void}
 */
function addEmailJoinFindings(state, finalRoot, idByRoot) {
  for (const emailJoin of state.emailJoins) {
    state.findings.push(new ReceiptFinding({
      code: "household.shared-email",
      severity: "warning",
      message: `Donors ${state.ordered[emailJoin.first].id} and ${state.ordered[emailJoin.joining].id} share the email ${emailJoin.email}; review the household.`,
      subjectId: idByRoot.get(finalRoot[emailJoin.joining]),
    }));
  }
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
