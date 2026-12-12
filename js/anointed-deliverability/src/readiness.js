// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { readFileSync } from "node:fs";
import { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "./finding.js";
import { logError } from "./log.js";
import { MessageKind } from "./unsubscribe.js";

/**
 * How much mail the sender sends a day, which decides the bulk-sender requirements. `none` is the undetermined value
 * and `SenderProfile` rejects it: the caller states the volume, and the kit never infers it from a record.
 */
export const SenderVolume = Object.freeze({
  None: "none",
  Bulk: "bulk",
  NonBulk: "nonBulk",
});

/**
 * How one readiness requirement came out. `none` is the undetermined value and a score never reports it.
 * `notAssessed` means the caller did not supply the input the requirement needs, so it is not a pass; `notApplicable`
 * means the row does not apply to this profile.
 */
export const RequirementStatus = Object.freeze({
  None: "none",
  Passed: "passed",
  Failed: "failed",
  NotAssessed: "notAssessed",
  NotApplicable: "notApplicable",
});

const VOLUMES = Object.freeze(Object.values(SenderVolume));
const KINDS = Object.freeze(Object.values(MessageKind));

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
const SPAM_RATE_THRESHOLD = 0.3;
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

const DEFAULT_TABLE = new URL("../data/readiness-weights.json", import.meta.url);

/**
 * What the caller sends: the volume, which decides the bulk-sender requirements, the message kind, which decides the
 * one-click unsubscribe requirement, and the optional spam rate from the provider's postmaster tools, which no DNS
 * record carries. Every value is validated here, so the score never guesses a default.
 */
export class SenderProfile {
  /**
   * @param {"bulk"|"nonBulk"} volume The sending volume. `none` is rejected.
   * @param {"marketing"|"transactional"} kind The message kind. `none` is rejected.
   * @param {number|null} [spamRatePercent] The spam rate as a percentage, 0 to 100, or null when it is unknown.
   * @throws {TypeError} The volume or the message kind is undetermined, or the spam rate is outside 0 to 100.
   */
  constructor(volume, kind, spamRatePercent = null) {
    if (!VOLUMES.includes(volume) || volume === SenderVolume.None) {
      throw new TypeError("A sender profile needs a volume: bulk or nonBulk.");
    }
    if (!KINDS.includes(kind) || kind === MessageKind.None) {
      throw new TypeError("A sender profile needs a message kind: marketing or transactional.");
    }
    if (spamRatePercent !== null && (typeof spamRatePercent !== "number" || Number.isNaN(spamRatePercent) || spamRatePercent < 0 || spamRatePercent > 100)) {
      throw new TypeError("A spam rate must be 0 to 100 percent, or null.");
    }

    this.volume = volume;
    this.kind = kind;
    this.spamRatePercent = spamRatePercent;
    Object.freeze(this);
  }
}

/**
 * The check results the score reads. SPF, DKIM and DMARC are required because every sender needs them; the unsubscribe
 * and PTR results are optional, and null means the caller did not run that check, which makes its requirement
 * `notAssessed` rather than a pass.
 */
export class ReadinessInput {
  /**
   * @param {object} spf The SPF result.
   * @param {object} dkim The DKIM result.
   * @param {object} dmarc The DMARC result.
   * @param {object|null} [unsubscribe] The unsubscribe header result, or null when the header was not checked.
   * @param {object|null} [ptr] The reverse DNS result, or null when no sending address was checked.
   * @throws {TypeError} A required result is missing.
   */
  constructor(spf, dkim, dmarc, unsubscribe = null, ptr = null) {
    if (spf === null || typeof spf !== "object") {
      throw new TypeError("The readiness input needs the SPF result.");
    }
    if (dkim === null || typeof dkim !== "object") {
      throw new TypeError("The readiness input needs the DKIM result.");
    }
    if (dmarc === null || typeof dmarc !== "object") {
      throw new TypeError("The readiness input needs the DMARC result.");
    }

    this.spf = spf;
    this.dkim = dkim;
    this.dmarc = dmarc;
    this.unsubscribe = unsubscribe;
    this.ptr = ptr;
    Object.freeze(this);
  }
}

/**
 * How one requirement came out for one provider: its stable id, the status, whether the sender is not ready while the
 * requirement is failed or not assessed, and its weight in the score.
 */
export class RequirementResult {
  /**
   * @param {string} id The stable requirement id from the table.
   * @param {"passed"|"failed"|"notAssessed"|"notApplicable"} status How the requirement came out.
   * @param {boolean} hard True when the sender is not ready while the requirement is failed or not assessed.
   * @param {number} weight The weight of the requirement in the score, 0 to 100.
   * @throws {TypeError} A value is missing.
   */
  constructor(id, status, hard, weight) {
    if (typeof id !== "string" || id.trim() === "") {
      throw new TypeError("A requirement result needs an id.");
    }
    this.id = id;
    this.status = status;
    this.hard = hard;
    this.weight = weight;
    Object.freeze(this);
  }
}

/**
 * The readiness of one provider: the score from 0 to 100 (null when nothing could be scored), whether the sender is
 * ready, every requirement in table order, and the failed and not-assessed ids in table order.
 */
export class ProviderReadiness {
  /**
   * @param {string} provider The provider: `gmail` or `yahoo`.
   * @param {boolean} ready True when no hard requirement failed or went unassessed.
   * @param {number|null} score The weighted score, or null when no requirement could be scored.
   * @param {RequirementResult[]} requirements Every requirement of the provider, in table order.
   * @param {string[]} failed The failed requirement ids, in table order.
   * @param {string[]} notAssessed The not-assessed requirement ids, in table order.
   * @throws {TypeError} A list is not an array or a value is missing.
   */
  constructor(provider, ready, score, requirements, failed, notAssessed) {
    if (typeof provider !== "string" || provider.trim() === "") {
      throw new TypeError("A provider result needs the provider name.");
    }
    if (!Array.isArray(requirements) || !Array.isArray(failed) || !Array.isArray(notAssessed)) {
      throw new TypeError("A provider result needs the requirement, failed and not-assessed lists.");
    }

    this.provider = provider;
    this.ready = ready;
    this.score = score;
    this.requirements = Object.freeze([...requirements]);
    this.failed = Object.freeze([...failed]);
    this.notAssessed = Object.freeze([...notAssessed]);
    Object.freeze(this);
  }
}

/**
 * The readiness of both providers and the findings behind it. `toJSON()` writes the shape the .NET `ToJson()` writes.
 */
export class ReadinessReport {
  #providers;

  #findings;

  /**
   * @param {ProviderReadiness[]} providers The provider results, gmail first.
   * @param {DeliverabilityFinding[]} findings The findings, sorted by severity descending, then code and evidence.
   * @throws {TypeError} A list is not an array.
   */
  constructor(providers, findings) {
    if (!Array.isArray(providers) || !Array.isArray(findings)) {
      throw new TypeError("A readiness report needs a list of providers and a list of findings.");
    }

    this.#providers = Object.freeze([...providers]);
    this.#findings = Object.freeze([...findings]);
    Object.freeze(this);
  }

  /** The provider results, gmail first and then yahoo. */
  get providers() {
    return this.#providers;
  }

  /** The findings, sorted by severity descending, then code and evidence. */
  get findings() {
    return this.#findings;
  }

  /**
   * The report as the JSON shape the .NET `ToJson()` writes:
   * `{providers: [{provider, ready, score, requirements: [{id, status, hard, weight}], failed, notAssessed}],
   * findings: [{code, severity, message, evidence, docUrl}]}`.
   *
   * @returns {object} The plain object.
   */
  toJSON() {
    return {
      providers: this.#providers.map((provider) => ({
        provider: provider.provider,
        ready: provider.ready,
        score: provider.score,
        requirements: provider.requirements.map((requirement) => ({
          id: requirement.id,
          status: requirement.status,
          hard: requirement.hard,
          weight: requirement.weight,
        })),
        failed: [...provider.failed],
        notAssessed: [...provider.notAssessed],
      })),
      findings: this.#findings.map((finding) => ({
        code: finding.code,
        severity: finding.severity,
        message: finding.message,
        evidence: finding.evidence,
        docUrl: finding.docUrl,
      })),
    };
  }
}

/**
 * Turns the SPF, DKIM, DMARC, unsubscribe and PTR results into one 0 to 100 readiness score and a ready flag per
 * provider (Gmail and Yahoo), driven by a requirements table that can change without a code change. The score is the
 * weighted share of the requirements that passed, rounded away from zero; any failed hard requirement caps it at 69,
 * and a requirement whose input was not supplied is not assessed rather than passed.
 */
export class ReadinessScorer {
  #rows;

  /**
   * @param {object[]} rows The validated requirement rows. Only `load` and `loadDefault` call it.
   */
  constructor(rows) {
    this.#rows = Object.freeze([...rows]);
    Object.freeze(this);
  }

  /**
   * Loads the requirement table the package ships.
   *
   * @returns {ReadinessScorer} The scorer.
   * @throws {Error} The table is invalid.
   */
  static loadDefault() {
    return ReadinessScorer.load(readFileSync(DEFAULT_TABLE, "utf8"));
  }

  /**
   * Loads an alternative requirement table, so a weight can change without a code change.
   *
   * @param {string} requirementsJson The JSON array of requirement rows.
   * @returns {ReadinessScorer} The scorer.
   * @throws {TypeError} The text is missing.
   * @throws {Error} A row has an unknown field, an unknown check name, an unknown provider, an id that repeats within
   *   its provider, or a value outside the allowed range, or a provider has no row, or the text is not valid JSON.
   */
  static load(requirementsJson) {
    if (typeof requirementsJson !== "string") {
      throw new TypeError("The readiness score needs a requirement table as JSON text.");
    }

    let root;
    try {
      root = JSON.parse(requirementsJson);
    } catch (error) {
      logError("readiness.load", "The readiness table is not valid JSON, so no score can be made from it.", error);
      throw new Error(`The readiness table is not valid JSON: ${error.message}`);
    }
    if (!Array.isArray(root)) {
      throw new Error("The readiness table must be a JSON array of rows.");
    }

    const rows = root.map((element, index) => parseRow(element, index));
    ensureProviderRow(rows, GMAIL);
    ensureProviderRow(rows, YAHOO);
    return new ReadinessScorer(rows);
  }

  /**
   * Scores both providers for one sender profile.
   *
   * @param {ReadinessInput} input The check results.
   * @param {SenderProfile} profile The sending volume, the message kind and the optional spam rate.
   * @returns {ReadinessReport} The provider results and the findings.
   * @throws {TypeError} The input or the profile is missing or not the right shape.
   */
  score(input, profile) {
    if (!(input instanceof ReadinessInput)) {
      throw new TypeError("The readiness score needs a ReadinessInput.");
    }
    if (!(profile instanceof SenderProfile)) {
      throw new TypeError("The readiness score needs a SenderProfile.");
    }

    const findings = new DeliverabilityReport();
    const providers = [
      this.#scoreProvider(GMAIL, input, profile, findings),
      this.#scoreProvider(YAHOO, input, profile, findings),
    ];
    return new ReadinessReport(providers, findings.findings);
  }

  /**
   * Scores one provider from its rows, in table order.
   *
   * @param {string} provider The provider.
   * @param {ReadinessInput} input The check results.
   * @param {SenderProfile} profile The sender profile.
   * @param {DeliverabilityReport} findings The report that collects findings.
   * @returns {ProviderReadiness} The provider result.
   */
  #scoreProvider(provider, input, profile, findings) {
    const results = [];
    const failed = [];
    const notAssessed = [];
    let passedWeight = 0;
    let failedWeight = 0;
    let hardFailed = false;
    let hardNotAssessed = false;

    for (const row of this.#rows) {
      if (row.provider !== provider) {
        continue;
      }

      const status = evaluate(row, input, profile);
      results.push(new RequirementResult(row.id, status, row.hard, row.weight));

      if (status === RequirementStatus.Passed) {
        passedWeight += row.weight;
      } else if (status === RequirementStatus.Failed) {
        failedWeight += row.weight;
        failed.push(row.id);
      } else if (status === RequirementStatus.NotAssessed) {
        notAssessed.push(row.id);
      }

      if (status === RequirementStatus.Failed && row.hard) {
        hardFailed = true;
        const reason = row.bulkOnly
          ? " and it is a hard requirement for bulk senders."
          : " and it is a hard requirement.";
        findings.add(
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
          hardNotAssessed = true;
        }
        findings.add(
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

    let score = null;
    const denominator = passedWeight + failedWeight;
    if (denominator > 0) {
      let rounded = Math.round((100 * passedWeight) / denominator);
      if (hardFailed && rounded > HARD_FAILURE_SCORE_CAP) {
        rounded = HARD_FAILURE_SCORE_CAP;
      }
      score = rounded;
    }

    const ready = !hardFailed && !hardNotAssessed;
    return new ProviderReadiness(provider, ready, score, results, failed, notAssessed);
  }
}

/**
 * Scores Gmail and Yahoo with the requirement table the package ships, so a caller who wants the usual answer needs no
 * scorer of its own. A custom table goes through `ReadinessScorer.load(text)` and `score`.
 *
 * @param {ReadinessInput} input The check results.
 * @param {SenderProfile} profile The sending volume, the message kind and the optional spam rate.
 * @returns {ReadinessReport} The provider results and the findings.
 * @throws {TypeError} The input or the profile is missing or not the right shape.
 */
export function scoreReadiness(input, profile) {
  return sharedScorer().score(input, profile);
}

/** The scorer over the shipped table, built on first use and reused after that. */
let defaultScorer = null;

/**
 * Returns the scorer over the table the package ships, building it once. A caller that scores in a loop must not pay a
 * file read, a JSON parse and a table validation on every call, so this is the one place the default is built.
 *
 * @returns {ReadinessScorer} The shared scorer.
 * @throws {Error} The shipped table is missing or invalid.
 */
function sharedScorer() {
  if (defaultScorer === null) {
    defaultScorer = ReadinessScorer.loadDefault();
  }
  return defaultScorer;
}

/**
 * Applies the row to the profile and the check results.
 *
 * @param {object} row The requirement row.
 * @param {ReadinessInput} input The check results.
 * @param {SenderProfile} profile The sender profile.
 * @returns {"passed"|"failed"|"notAssessed"|"notApplicable"} How the requirement came out.
 */
function evaluate(row, input, profile) {
  if (row.bulkOnly && profile.volume === SenderVolume.NonBulk) {
    return RequirementStatus.NotApplicable;
  }
  if (row.marketingOnly && profile.kind === MessageKind.Transactional) {
    return RequirementStatus.NotApplicable;
  }

  if (row.check === SPF_CHECK) {
    return hasError(input.spf.findings) ? RequirementStatus.Failed : RequirementStatus.Passed;
  }
  if (row.check === DKIM_CHECK) {
    return hasUsableDkimKey(input.dkim) ? RequirementStatus.Passed : RequirementStatus.Failed;
  }
  if (row.check === DMARC_CHECK) {
    return evaluateDmarc(input.dmarc);
  }
  if (row.check === UNSUBSCRIBE_CHECK) {
    return evaluateUnsubscribe(input.unsubscribe);
  }
  if (row.check === PTR_CHECK) {
    return evaluatePtr(input.ptr);
  }
  if (row.check === SPAM_RATE_CHECK) {
    return evaluateSpamRate(profile.spamRatePercent);
  }
  return RequirementStatus.NotAssessed;
}

/**
 * Decides the DMARC requirement: a policy, a failure, or an undetermined answer that DNS hid.
 *
 * @param {object} dmarc The DMARC result.
 * @returns {"passed"|"failed"|"notAssessed"} How the requirement came out.
 */
function evaluateDmarc(dmarc) {
  if (dmarc.effectivePolicy === "none") {
    return RequirementStatus.NotAssessed;
  }
  if (hasError(dmarc.findings)) {
    return RequirementStatus.Failed;
  }

  const publishes = ["noneMonitor", "quarantine", "reject"].includes(dmarc.effectivePolicy);
  return publishes ? RequirementStatus.Passed : RequirementStatus.Failed;
}

/**
 * Decides the one-click unsubscribe requirement, which is unknown when the header was not checked.
 *
 * @param {object|null} unsubscribe The unsubscribe result, or null.
 * @returns {"passed"|"failed"|"notAssessed"} How the requirement came out.
 */
function evaluateUnsubscribe(unsubscribe) {
  if (unsubscribe === null || typeof unsubscribe !== "object") {
    return RequirementStatus.NotAssessed;
  }
  return unsubscribe.oneClickReady ? RequirementStatus.Passed : RequirementStatus.Failed;
}

/**
 * Decides the forward-confirmed reverse DNS requirement, which is unknown without addresses.
 *
 * @param {object|null} ptr The reverse DNS result, or null.
 * @returns {"passed"|"failed"|"notAssessed"} How the requirement came out.
 */
function evaluatePtr(ptr) {
  if (ptr === null || typeof ptr !== "object" || !Array.isArray(ptr.ips) || ptr.ips.length === 0) {
    return RequirementStatus.NotAssessed;
  }
  return hasError(ptr.findings) ? RequirementStatus.Failed : RequirementStatus.Passed;
}

/**
 * Decides the spam rate requirement, which is unknown without a value from the caller.
 *
 * @param {number|null} spamRatePercent The spam rate, or null.
 * @returns {"passed"|"failed"|"notAssessed"} How the requirement came out.
 */
function evaluateSpamRate(spamRatePercent) {
  if (spamRatePercent === null || typeof spamRatePercent !== "number") {
    return RequirementStatus.NotAssessed;
  }
  return spamRatePercent < SPAM_RATE_THRESHOLD ? RequirementStatus.Passed : RequirementStatus.Failed;
}

/**
 * Checks whether any selector has a key receivers would use.
 *
 * @param {object} dkim The DKIM result.
 * @returns {boolean} True when one selector is found, usable, not revoked and at least 1024 bits, or ed25519.
 */
function hasUsableDkimKey(dkim) {
  if (!Array.isArray(dkim.selectors)) {
    return false;
  }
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
  return Array.isArray(findings) && findings.some((finding) => finding.severity === DeliverabilitySeverity.Error);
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
 * Reads one table row and validates every field.
 *
 * @param {object} element The row.
 * @param {number} index The row position, for the error message.
 * @returns {object} The row.
 * @throws {Error} The row is not an object or a value is unknown or out of range.
 */
function parseRow(element, index) {
  if (element === null || typeof element !== "object" || Array.isArray(element)) {
    throw new Error(`Requirement row ${index} is not a JSON object.`);
  }

  for (const key of Object.keys(element)) {
    if (!KNOWN_FIELDS.includes(key)) {
      throw new Error(`Requirement row ${index} has the unknown field ${key}.`);
    }
  }

  const id = requiredString(element, "id", index);
  const provider = requiredString(element, "provider", index);
  if (provider !== GMAIL && provider !== YAHOO) {
    throw new Error(`Requirement row ${index} names the unknown provider ${provider}.`);
  }

  const check = requiredString(element, "check", index);
  if (!KNOWN_CHECKS.includes(check)) {
    throw new Error(`Requirement row ${index} names the unknown check ${check}.`);
  }

  const hard = requiredBoolean(element, "hard", index);
  const bulkOnly = requiredBoolean(element, "bulkOnly", index);
  const marketingOnly = requiredBoolean(element, "marketingOnly", index);
  const weight = requiredWeight(element, index);
  const source = requiredString(element, "source", index);

  return Object.freeze({ id, provider, check, hard, bulkOnly, marketingOnly, weight, source });
}

/**
 * Checks that a provider has at least one row, so neither provider is silently missing.
 *
 * @param {object[]} rows The parsed rows.
 * @param {string} provider The provider that must appear.
 * @returns {void}
 * @throws {Error} The provider has no row, or an id repeats within one provider.
 */
function ensureProviderRow(rows, provider) {
  const ids = [];
  for (const row of rows) {
    if (row.provider !== provider) {
      continue;
    }
    if (ids.includes(row.id)) {
      throw new Error(`The requirement table repeats the id ${row.id} for ${provider}.`);
    }
    ids.push(row.id);
  }

  if (ids.length === 0) {
    throw new Error(`The requirement table has no row for ${provider}.`);
  }
}

/**
 * Reads a required non-blank string field.
 *
 * @param {object} element The row.
 * @param {string} name The field name.
 * @param {number} index The row position.
 * @returns {string} The text.
 * @throws {Error} The field is missing, not a string or blank.
 */
function requiredString(element, name, index) {
  const value = element[name];
  if (typeof value !== "string") {
    throw new Error(`Requirement row ${index} needs a string ${name}.`);
  }
  if (value.trim() === "") {
    throw new Error(`Requirement row ${index} has a blank ${name}.`);
  }
  return value;
}

/**
 * Reads a required boolean field.
 *
 * @param {object} element The row.
 * @param {string} name The field name.
 * @param {number} index The row position.
 * @returns {boolean} The value.
 * @throws {Error} The field is missing or not a boolean.
 */
function requiredBoolean(element, name, index) {
  const value = element[name];
  if (typeof value !== "boolean") {
    throw new Error(`Requirement row ${index} needs a boolean ${name}.`);
  }
  return value;
}

/**
 * Reads the required weight, an integer from 0 to 100.
 *
 * @param {object} element The row.
 * @param {number} index The row position.
 * @returns {number} The weight.
 * @throws {Error} The weight is missing, not an integer or outside 0 to 100.
 */
function requiredWeight(element, index) {
  const value = element.weight;
  if (!Number.isInteger(value)) {
    throw new Error(`Requirement row ${index} needs an integer weight.`);
  }
  if (value < 0 || value > 100) {
    throw new Error(`Requirement row ${index} has a weight outside 0 to 100.`);
  }
  return value;
}
