// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { readFileSync } from "node:fs";
import { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "./finding.js";
import { logWarning } from "./logging.js";
import { MessageKind } from "./unsubscribe.js";

const DEFAULT_TABLE_URL = new URL("../data/readiness-weights.json", import.meta.url);

const GMAIL = "gmail";
const YAHOO = "yahoo";
const SPF_CHECK = "spf-valid";
const DKIM_CHECK = "dkim-valid";
const DMARC_CHECK = "dmarc-published";
const UNSUBSCRIBE_CHECK = "unsubscribe-one-click";
const PTR_CHECK = "ptr-forward-confirmed";
const SPAM_RATE_CHECK = "spam-rate-below-0.30";
const FAILED_CODE = "readiness.requirement-failed";
const NOT_ASSESSED_CODE = "readiness.not-assessed";
const HARD_FAILURE_SCORE_CAP = 69;
const SPAM_RATE_THRESHOLD_SCALED = 3000;
const SCALE_DIGITS = 4;
const MINIMUM_RSA_KEY_BITS = 1024;
const ED25519_KEY_BITS = 256;

const KNOWN_CHECKS = Object.freeze([
  SPF_CHECK,
  DKIM_CHECK,
  DMARC_CHECK,
  UNSUBSCRIBE_CHECK,
  PTR_CHECK,
  SPAM_RATE_CHECK,
  "tls",
  "rfc5322-format",
]);

const KNOWN_FIELDS = Object.freeze(["id", "provider", "check", "hard", "bulkOnly", "marketingOnly", "weight", "source"]);

/** How much mail the sender sends a day, which decides the bulk-sender requirements. `none` is rejected. */
export const SenderVolume = Object.freeze({
  None: "none",
  Bulk: "bulk",
  NonBulk: "nonBulk",
});

/**
 * How one readiness requirement came out. `notAssessed` means the caller did not supply the input the requirement
 * needs, so it is not a pass; `notApplicable` means the row does not apply to this profile.
 */
export const RequirementStatus = Object.freeze({
  None: "none",
  Passed: "passed",
  Failed: "failed",
  NotAssessed: "notAssessed",
  NotApplicable: "notApplicable",
});

/**
 * Turns the SPF, DKIM, DMARC, unsubscribe and PTR results into one 0 to 100 readiness score and a ready flag per
 * provider (Gmail and Yahoo), driven by the requirements table that ships in `data/readiness-weights.json`, the same
 * file the .NET package embeds. The score is the weighted share of the requirements that passed, rounded away from
 * zero; any failed hard requirement caps it at 69, and a requirement whose input was not supplied is not assessed
 * rather than passed.
 *
 * @param {{spf: object, dkim: object, dmarc: object, unsubscribe?: object|null, ptr?: object|null}} input The check
 *   results. SPF, DKIM and DMARC are required; a missing unsubscribe or PTR result counts as not assessed.
 * @param {{volume: string, kind: string, spamRatePercent?: string|number|null}} profile What the caller sends.
 * @returns {{providers: readonly object[], findings: readonly DeliverabilityFinding[]}} The provider results, Gmail
 *   first, and the findings sorted deterministically.
 * @throws {TypeError} A required result is missing, the volume or the message kind is undetermined, or the spam rate
 *   is not a percentage from 0 to 100.
 */
export function scoreReadiness(input, profile) {
  return scoreWithRows(input, profile, loadDefaultRows());
}

/**
 * Scores both providers against an alternative requirement table, so a weight can change without a code change.
 *
 * @param {{spf: object, dkim: object, dmarc: object, unsubscribe?: object|null, ptr?: object|null}} input The check
 *   results.
 * @param {{volume: string, kind: string, spamRatePercent?: string|number|null}} profile What the caller sends.
 * @param {string} requirementsJson The JSON array of requirement rows.
 * @returns {{providers: readonly object[], findings: readonly DeliverabilityFinding[]}} The provider results and the
 *   findings.
 * @throws {TypeError} The JSON is not an array of valid rows, a provider has no row, or an input is missing.
 */
export function scoreReadinessWithTable(input, profile, requirementsJson) {
  if (typeof requirementsJson !== "string") {
    throw new TypeError("The requirements JSON must be a string.");
  }

  let parsed;
  try {
    parsed = JSON.parse(requirementsJson);
  } catch (error) {
    logWarning("The readiness requirement table is not valid JSON.", error);
    throw new TypeError(`The requirement table is not valid JSON: ${error.message}`, { cause: error });
  }

  return scoreWithRows(input, profile, parseRows(parsed));
}

/**
 * Reads the requirement table shipped in this package.
 *
 * @returns {string} The table text.
 */
export function readDefaultRequirementsJson() {
  return readFileSync(DEFAULT_TABLE_URL, "utf8");
}

/**
 * Scores both providers for one sender profile.
 *
 * @param {object} input The check results.
 * @param {object} profile The sender profile.
 * @param {object[]} rows The requirement rows.
 * @returns {{providers: readonly object[], findings: readonly DeliverabilityFinding[]}} The report.
 */
function scoreWithRows(input, profile, rows) {
  const checked = checkInput(input);
  const sender = checkProfile(profile);
  const report = new DeliverabilityReport();
  const providers = [
    scoreProvider(GMAIL, checked, sender, rows, report),
    scoreProvider(YAHOO, checked, sender, rows, report),
  ];

  return Object.freeze({
    providers: Object.freeze(providers),
    findings: Object.freeze([...report.findings]),
  });
}

/**
 * Validates the check results.
 *
 * @param {object} input The input.
 * @returns {object} The input.
 * @throws {TypeError} A required result is missing.
 */
function checkInput(input) {
  if (!isObject(input)) {
    throw new TypeError("The readiness input is an object of check results.");
  }
  requireResultProperty(input.spf, "findings", "The readiness input needs the SPF result.");
  requireResultProperty(input.dkim, "selectors", "The readiness input needs the DKIM result.");
  requireResultProperty(input.dmarc, "findings", "The readiness input needs the DMARC result.");
  return input;
}

/**
 * Tells whether a value is a non-null, non-array object.
 *
 * @param {unknown} value The value.
 * @returns {boolean} True when the value is an object.
 */
function isObject(value) {
  return value !== null && typeof value === "object" && !Array.isArray(value);
}

/**
 * Requires a check result to be an object with a named array property.
 *
 * @param {unknown} result The check result.
 * @param {string} property The array property name.
 * @param {string} message The error message.
 * @throws {TypeError} The result is missing or does not have the array.
 */
function requireResultProperty(result, property, message) {
  if (result === null || typeof result !== "object" || !Array.isArray(result[property])) {
    throw new TypeError(message);
  }
}

/**
 * Validates the sender profile.
 *
 * @param {object} profile The profile.
 * @returns {{volume: string, kind: string, spamRate: number|null}} The checked profile.
 * @throws {TypeError} The volume or the kind is undetermined, or the spam rate is outside 0 to 100.
 */
function checkProfile(profile) {
  if (!isObject(profile)) {
    throw new TypeError("A sender profile object is required.");
  }
  if (!isValidVolume(profile.volume)) {
    throw new TypeError("A sender profile needs a volume: bulk or nonBulk.");
  }
  if (!isValidKind(profile.kind)) {
    throw new TypeError("A sender profile needs a message kind: marketing or transactional.");
  }

  const spamRate = checkSpamRate(profile.spamRatePercent);
  return { volume: profile.volume, kind: profile.kind, spamRate };
}

/**
 * Tells whether the volume is a known sender volume.
 *
 * @param {string} volume The volume.
 * @returns {boolean} True when it is `bulk` or `nonBulk`.
 */
function isValidVolume(volume) {
  return volume === SenderVolume.Bulk || volume === SenderVolume.NonBulk;
}

/**
 * Tells whether the kind is a known message kind.
 *
 * @param {string} kind The message kind.
 * @returns {boolean} True when it is `marketing` or `transactional`.
 */
function isValidKind(kind) {
  return kind === MessageKind.Marketing || kind === MessageKind.Transactional;
}

/**
 * Parses the optional spam rate and checks that it is a percentage from 0 to 100.
 *
 * @param {string|number|null|undefined} value The profile's spam rate.
 * @returns {number|null} The scaled spam rate, or null when none was supplied.
 * @throws {TypeError} The spam rate is not a percentage from 0 to 100.
 */
function checkSpamRate(value) {
  if (value === undefined || value === null) {
    return null;
  }
  const spamRate = parseScaled(value);
  if (spamRate < 0 || spamRate > 100 * 10 ** SCALE_DIGITS) {
    throw new TypeError("A spam rate must be 0 to 100 percent.");
  }
  return spamRate;
}

/**
 * Scores one provider from its rows, in table order.
 *
 * @param {string} provider The provider.
 * @param {object} input The check results.
 * @param {object} profile The checked profile.
 * @param {object[]} rows The requirement rows.
 * @param {DeliverabilityReport} report The report that collects findings.
 * @returns {object} The provider result.
 */
function scoreProvider(provider, input, profile, rows, report) {
  const tally = createTotals();

  for (const row of rows) {
    if (row.provider !== provider) {
      continue;
    }
    tallyRow(tally, row, provider, input, profile, report);
  }

  return Object.freeze({
    provider,
    ready: !tally.hardFailed && !tally.hardNotAssessed,
    score: computeScore(tally),
    requirements: Object.freeze(tally.requirements),
    failed: Object.freeze(tally.failed),
    notAssessed: Object.freeze(tally.notAssessed),
  });
}

/**
 * Creates the running totals for one provider.
 *
 * @returns {object} The totals.
 */
function createTotals() {
  return {
    requirements: [],
    passedWeight: 0,
    failedWeight: 0,
    failed: [],
    notAssessed: [],
    hardFailed: false,
    hardNotAssessed: false,
  };
}

/**
 * Applies one requirement row to the provider tally, in table order.
 *
 * @param {object} tally The running totals for the provider.
 * @param {object} row The requirement row.
 * @param {string} provider The provider.
 * @param {object} input The check results.
 * @param {object} profile The checked profile.
 * @param {DeliverabilityReport} report The report that collects findings.
 * @returns {void}
 */
function tallyRow(tally, row, provider, input, profile, report) {
  const status = evaluate(row, input, profile);
  tally.requirements.push(Object.freeze({ id: row.id, status, hard: row.hard, weight: row.weight }));

  if (status === RequirementStatus.Passed) {
    tally.passedWeight += row.weight;
  } else if (status === RequirementStatus.Failed) {
    tally.failedWeight += row.weight;
    tally.failed.push(row.id);
  } else if (status === RequirementStatus.NotAssessed) {
    tally.notAssessed.push(row.id);
  }

  addRowFindings(report, tally, row, provider, status);
}

/**
 * Adds the findings one row's status produces and records whether it blocks readiness.
 *
 * @param {DeliverabilityReport} report The report that collects findings.
 * @param {object} tally The running totals for the provider.
 * @param {object} row The requirement row.
 * @param {string} provider The provider.
 * @param {string} status How the requirement came out.
 * @returns {void}
 */
function addRowFindings(report, tally, row, provider, status) {
  if (status === RequirementStatus.Failed && row.hard) {
    tally.hardFailed = true;
    const reason = row.bulkOnly ? " and it is a hard requirement for bulk senders." : " and it is a hard requirement.";
    report.add(
      new DeliverabilityFinding(
        FAILED_CODE,
        DeliverabilitySeverity.Error,
        `The ${label(provider)} requirement ${row.id} is not met${reason}`,
        `${provider}:${row.id}`,
        row.source,
      ),
    );
  }
  if (status === RequirementStatus.NotAssessed) {
    if (row.hard) {
      tally.hardNotAssessed = true;
    }
    report.add(
      new DeliverabilityFinding(
        NOT_ASSESSED_CODE,
        DeliverabilitySeverity.Info,
        `The ${label(provider)} requirement ${row.id} was not assessed, so it is not counted as a pass.`,
        `${provider}:${row.id}`,
        row.source,
      ),
    );
  }
}

/**
 * Computes the weighted score, capped when a hard requirement failed.
 *
 * @param {object} totals The running totals.
 * @returns {number|null} The score, or null when no assessed requirement had weight.
 */
function computeScore(totals) {
  const denominator = totals.passedWeight + totals.failedWeight;
  if (denominator <= 0) {
    return null;
  }
  let rounded = roundHalfAwayFromZero((100 * totals.passedWeight) / denominator);
  if (totals.hardFailed && rounded > HARD_FAILURE_SCORE_CAP) {
    rounded = HARD_FAILURE_SCORE_CAP;
  }
  return rounded;
}

// Lookup table mapping each check to its evaluator.
const CHECK_EVALUATORS = Object.freeze({
  [SPF_CHECK]: (input) => hasError(input.spf.findings) ? RequirementStatus.Failed : RequirementStatus.Passed,
  [DKIM_CHECK]: (input) => hasUsableDkimKey(input.dkim) ? RequirementStatus.Passed : RequirementStatus.Failed,
  [DMARC_CHECK]: (input) => evaluateDmarc(input.dmarc),
  [UNSUBSCRIBE_CHECK]: (input) => evaluateUnsubscribe(input.unsubscribe),
  [PTR_CHECK]: (input) => evaluatePtr(input.ptr),
  [SPAM_RATE_CHECK]: (_input, profile) => evaluateSpamRate(profile.spamRate),
});

/**
 * Tells whether the row applies to this sender profile.
 *
 * @param {object} row The requirement row.
 * @param {object} profile The checked profile.
 * @returns {boolean} True when the row does not apply.
 */
function isNotApplicable(row, profile) {
  if (row.bulkOnly && profile.volume === SenderVolume.NonBulk) {
    return true;
  }
  return row.marketingOnly && profile.kind === MessageKind.Transactional;
}

/**
 * Applies the row to the profile and the check results.
 *
 * @param {object} row The requirement row.
 * @param {object} input The check results.
 * @param {object} profile The checked profile.
 * @returns {string} How the requirement came out.
 */
function evaluate(row, input, profile) {
  if (isNotApplicable(row, profile)) {
    return RequirementStatus.NotApplicable;
  }
  return evaluateCheck(row.check, input, profile);
}

/**
 * Runs the evaluator for one check name.
 *
 * @param {string} check The check name.
 * @param {object} input The check results.
 * @param {object} profile The checked profile.
 * @returns {string} How the requirement came out.
 */
function evaluateCheck(check, input, profile) {
  const evaluator = CHECK_EVALUATORS[check];
  if (evaluator === undefined) {
    return RequirementStatus.NotAssessed;
  }
  return evaluator(input, profile);
}

/**
 * Decides the DMARC requirement: a policy, a failure, or an undetermined answer that DNS hid.
 *
 * @param {object} dmarc The DMARC result.
 * @returns {string} How the requirement came out.
 */
function evaluateDmarc(dmarc) {
  if (dmarc.effectivePolicy === "none") {
    return RequirementStatus.NotAssessed;
  }
  if (hasError(dmarc.findings)) {
    return RequirementStatus.Failed;
  }
  const publishes = dmarc.effectivePolicy === "noneMonitor"
    || dmarc.effectivePolicy === "quarantine"
    || dmarc.effectivePolicy === "reject";
  return publishes ? RequirementStatus.Passed : RequirementStatus.Failed;
}

/**
 * Decides the one-click unsubscribe requirement, which is unknown when the header was not checked.
 *
 * @param {object|null|undefined} unsubscribe The unsubscribe result, or null.
 * @returns {string} How the requirement came out.
 */
function evaluateUnsubscribe(unsubscribe) {
  if (unsubscribe === null || unsubscribe === undefined) {
    return RequirementStatus.NotAssessed;
  }
  return unsubscribe.oneClickReady ? RequirementStatus.Passed : RequirementStatus.Failed;
}

/**
 * Decides the forward-confirmed reverse DNS requirement, which is unknown without addresses.
 *
 * @param {object|null|undefined} ptr The reverse DNS result, or null.
 * @returns {string} How the requirement came out.
 */
function evaluatePtr(ptr) {
  if (ptr === null || ptr === undefined || !Array.isArray(ptr.ips) || ptr.ips.length === 0) {
    return RequirementStatus.NotAssessed;
  }
  return hasError(ptr.findings) ? RequirementStatus.Failed : RequirementStatus.Passed;
}

/**
 * Decides the spam rate requirement, which is unknown without a value from the caller.
 *
 * @param {number|null} spamRate The scaled spam rate, or null.
 * @returns {string} How the requirement came out.
 */
function evaluateSpamRate(spamRate) {
  if (spamRate === null) {
    return RequirementStatus.NotAssessed;
  }
  return spamRate < SPAM_RATE_THRESHOLD_SCALED ? RequirementStatus.Passed : RequirementStatus.Failed;
}

/**
 * Checks whether any selector has a key receivers would use.
 *
 * @param {object} dkim The DKIM result.
 * @returns {boolean} True when one selector is found, usable, not revoked and at least 1024 bits, or ed25519.
 */
function hasUsableDkimKey(dkim) {
  for (const selector of dkim.selectors) {
    if (!selector.found || selector.revoked || selector.testMode) {
      continue;
    }
    if (selector.keyType === "ed25519") {
      if (typeof selector.keyBits === "number" && selector.keyBits >= ED25519_KEY_BITS) {
        return true;
      }
      continue;
    }
    if (typeof selector.keyBits === "number" && selector.keyBits >= MINIMUM_RSA_KEY_BITS) {
      return true;
    }
  }
  return false;
}

/**
 * Checks whether a finding list carries an error.
 *
 * @param {object[]} findings The findings.
 * @returns {boolean} True when one finding is an error.
 */
function hasError(findings) {
  return findings.some((finding) => finding.severity === DeliverabilitySeverity.Error);
}

/**
 * Writes the provider as the sentence subject it is.
 *
 * @param {string} provider The provider.
 * @returns {string} `Gmail` or `Yahoo`.
 */
function label(provider) {
  return provider === GMAIL ? "Gmail" : "Yahoo";
}

/**
 * Rounds a number away from zero at the midpoint, the .NET `MidpointRounding.AwayFromZero` rule.
 *
 * @param {number} value The value.
 * @returns {number} The whole number.
 */
function roundHalfAwayFromZero(value) {
  return Math.sign(value) * Math.round(Math.abs(value));
}

/**
 * Reads a decimal of up to four places as an integer scaled by 10^4, so a comparison never drifts.
 *
 * @param {string|number} value The value.
 * @returns {number} The scaled integer.
 * @throws {TypeError} The value is not a finite decimal.
 */
function parseScaled(value) {
  const text = typeof value === "number" ? String(value) : value;
  if (typeof text !== "string" || !/^[+-]?\d+(\.\d+)?$/.test(text.trim())) {
    throw new TypeError("A spam rate must be a decimal number from 0 to 100.");
  }

  const trimmed = text.trim();
  const negative = trimmed.startsWith("-");
  const unsigned = trimmed.replace(/^[+-]/, "");
  const parts = unsigned.split(".");
  const whole = parts[0];
  const fraction = parts.length > 1 ? parts[1] : "";
  if (fraction.length > SCALE_DIGITS) {
    throw new TypeError("A spam rate takes at most four decimal places.");
  }

  const scaled = Number(whole) * 10 ** SCALE_DIGITS + Number(fraction.padEnd(SCALE_DIGITS, "0"));
  return negative ? -scaled : scaled;
}

/**
 * Reads the requirement table shipped in this package.
 *
 * @returns {object[]} The parsed rows.
 */
function loadDefaultRows() {
  return parseRows(JSON.parse(readDefaultRequirementsJson()));
}

/**
 * Validates the whole table.
 *
 * @param {unknown} parsed The parsed JSON.
 * @returns {object[]} The rows.
 * @throws {TypeError} The table is not an array of valid rows, or a provider has no row.
 */
function parseRows(parsed) {
  if (!Array.isArray(parsed)) {
    throw new TypeError("The requirement table must be a JSON array of rows.");
  }

  const rows = parsed.map((element, index) => parseRow(element, index));
  ensureProviderRow(rows, GMAIL);
  ensureProviderRow(rows, YAHOO);
  return rows;
}

/**
 * Reads one table row and validates every field.
 *
 * @param {unknown} element The row.
 * @param {number} index The row position, for the error message.
 * @returns {object} The row.
 * @throws {TypeError} The row is not an object or a value is unknown or out of range.
 */
function parseRow(element, index) {
  if (element === null || typeof element !== "object" || Array.isArray(element)) {
    throw new TypeError(`Requirement row ${index} is not a JSON object.`);
  }

  for (const name of Object.keys(element)) {
    if (!KNOWN_FIELDS.includes(name)) {
      throw new TypeError(`Requirement row ${index} has the unknown field ${name}.`);
    }
  }

  const id = requiredString(element, "id", index);
  const provider = requiredString(element, "provider", index);
  if (provider !== GMAIL && provider !== YAHOO) {
    throw new TypeError(`Requirement row ${index} names the unknown provider ${provider}.`);
  }

  const check = requiredString(element, "check", index);
  if (!KNOWN_CHECKS.includes(check)) {
    throw new TypeError(`Requirement row ${index} names the unknown check ${check}.`);
  }

  const hard = requiredBoolean(element, "hard", index);
  const bulkOnly = requiredBoolean(element, "bulkOnly", index);
  const marketingOnly = requiredBoolean(element, "marketingOnly", index);
  const weight = requiredWeight(element, index);
  const source = requiredString(element, "source", index);

  return { id, provider, check, hard, bulkOnly, marketingOnly, weight, source };
}

/**
 * Checks that a provider has at least one row, so neither provider is silently missing, and that an id appears once.
 *
 * @param {object[]} rows The parsed rows.
 * @param {string} provider The provider that must appear.
 * @returns {void}
 * @throws {TypeError} The provider has no row, or an id repeats within one provider.
 */
function ensureProviderRow(rows, provider) {
  const ids = [];
  for (const row of rows) {
    if (row.provider !== provider) {
      continue;
    }
    if (ids.includes(row.id)) {
      throw new TypeError(`The requirement table repeats the id ${row.id} for ${provider}.`);
    }
    ids.push(row.id);
  }

  if (ids.length === 0) {
    throw new TypeError(`The requirement table has no row for ${provider}.`);
  }
}

/**
 * Reads a required non-blank string field.
 *
 * @param {object} element The row.
 * @param {string} name The field.
 * @param {number} index The row position.
 * @returns {string} The value.
 */
function requiredString(element, name, index) {
  const value = element[name];
  if (typeof value !== "string" || value.trim() === "") {
    throw new TypeError(`Requirement row ${index} needs a string ${name}.`);
  }
  return value;
}

/**
 * Reads a required boolean field.
 *
 * @param {object} element The row.
 * @param {string} name The field.
 * @param {number} index The row position.
 * @returns {boolean} The value.
 */
function requiredBoolean(element, name, index) {
  const value = element[name];
  if (typeof value !== "boolean") {
    throw new TypeError(`Requirement row ${index} needs a boolean ${name}.`);
  }
  return value;
}

/**
 * Reads the weight, a whole number from 0 to 100.
 *
 * @param {object} element The row.
 * @param {number} index The row position.
 * @returns {number} The weight.
 */
function requiredWeight(element, index) {
  const value = element.weight;
  if (typeof value !== "number" || !Number.isInteger(value)) {
    throw new TypeError(`Requirement row ${index} needs an integer weight.`);
  }
  if (value < 0 || value > 100) {
    throw new TypeError(`Requirement row ${index} has a weight outside 0 to 100.`);
  }
  return value;
}
