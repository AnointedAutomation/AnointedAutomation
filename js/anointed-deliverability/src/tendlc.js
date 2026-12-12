// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { readFileSync } from "node:fs";
import { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "./finding.js";
import { logError, logWarning } from "./log.js";

/**
 * The campaign use case a US A2P 10DLC registration declares, using The Campaign Registry's standard names. `None` is
 * the undetermined value and means the registration names no use case, which the preflight reports as
 * `campaign.use-case-missing`. The values match the .NET `CampaignUseCase` member names, so one registration JSON reads
 * the same in both kits.
 */
export const CampaignUseCase = Object.freeze({
  None: "None",
  TwoFactorAuthentication: "TwoFactorAuthentication",
  AccountNotification: "AccountNotification",
  CustomerCare: "CustomerCare",
  DeliveryNotification: "DeliveryNotification",
  FraudAlert: "FraudAlert",
  HigherEducation: "HigherEducation",
  LowVolumeMixed: "LowVolumeMixed",
  Marketing: "Marketing",
  Mixed: "Mixed",
  PollingVoting: "PollingVoting",
  PublicServiceAnnouncement: "PublicServiceAnnouncement",
  SecurityAlert: "SecurityAlert",
  Charity: "Charity",
});

/**
 * How a recipient agreed to receive the campaign's text messages. `None` is the undetermined value. `Verbal` and
 * `Other` need written evidence in `optInEvidence`, because a carrier cannot audit a spoken or uncategorized consent
 * on its own. The values match the .NET `OptInMethod` member names.
 */
export const OptInMethod = Object.freeze({
  None: "None",
  WebForm: "WebForm",
  Keyword: "Keyword",
  PaperForm: "PaperForm",
  Verbal: "Verbal",
  Other: "Other",
});

const USE_CASES = Object.freeze(Object.values(CampaignUseCase));
const OPT_IN_METHODS = Object.freeze(Object.values(OptInMethod));

const REQUIRED_TEXT_FIELDS = Object.freeze(["brandLegalName", "description"]);
const OPTIONAL_TEXT_FIELDS = Object.freeze([
  "ein",
  "optInEvidence",
  "helpResponse",
  "messageFrequency",
  "privacyPolicyUrl",
  "privacyPolicyText",
  "termsUrl",
]);
const REQUIRED_LISTS = Object.freeze(["sampleMessages", "optOutKeywords", "helpKeywords"]);
const REQUIRED_FLAGS = Object.freeze([
  "messagesContainLinks",
  "messagesContainPhoneNumbers",
  "ageGatedContent",
  "prohibitedContent",
]);
const KNOWN_FIELDS = Object.freeze([
  ...REQUIRED_TEXT_FIELDS,
  ...OPTIONAL_TEXT_FIELDS,
  ...REQUIRED_LISTS,
  ...REQUIRED_FLAGS,
  "useCase",
  "optInMethod",
]);

const DEFAULT_TABLE = new URL("../data/tendlc-rules.json", import.meta.url);

const MATCH_OPTIONS = "i";
const SCHEME_URL = /\bhttps?:\/\/[^\s]+/gi;
const BARE_HOST = /\b[a-z0-9-]+(\.[a-z0-9-]+)+\/[^\s]*/gi;
const PRIVACY_STATEMENT = /(mobile|phone|sms|text).{0,80}\b(not|never)\b.{0,40}\b(share|shared|sold|sell)/i;
const PRIVACY_STATEMENT_SWAPPED = /\b(share|shared|sold|sell)\b.{0,40}\b(not|never)\b.{0,80}(mobile|phone|sms|text)/i;

/**
 * A US A2P 10DLC campaign registration draft: the brand, the use case, the description and sample messages, the opt-in
 * and opt-out flow, the help text, the policy links and the content flags a registry or carrier asks for. Every
 * property is read-only, and the strict constructor rejects an unknown field, a missing required field and a name that
 * is not a use case or opt-in method. A null optional text means "not supplied": a null `ein` means the brand has no
 * EIN, and a null `privacyPolicyText` means the caller did not supply the policy text to check.
 */
export class CampaignRegistration {
  /**
   * @param {object} draft The registration fields, with the same camelCase names as the .NET JSON loader.
   * @throws {TypeError} A field is missing, unknown or of the wrong type, or a name is not a use case or opt-in
   *   method.
   */
  constructor(draft) {
    if (draft === null || typeof draft !== "object" || Array.isArray(draft)) {
      throw new TypeError("A campaign registration needs a draft object.");
    }

    for (const key of Object.keys(draft)) {
      if (!KNOWN_FIELDS.includes(key)) {
        throw new TypeError(`The campaign registration has an unknown field: ${key}.`);
      }
    }
    for (const field of REQUIRED_TEXT_FIELDS) {
      if (typeof draft[field] !== "string") {
        throw new TypeError(`The campaign registration needs ${field}.`);
      }
    }
    for (const field of REQUIRED_LISTS) {
      if (!Array.isArray(draft[field]) || draft[field].some((entry) => typeof entry !== "string")) {
        throw new TypeError(`The campaign registration needs ${field} as a list of strings.`);
      }
    }
    for (const field of REQUIRED_FLAGS) {
      if (typeof draft[field] !== "boolean") {
        throw new TypeError(`The campaign registration needs the boolean ${field}.`);
      }
    }
    if (!USE_CASES.includes(draft.useCase)) {
      throw new TypeError(`The campaign registration names an unknown use case: ${draft.useCase}.`);
    }
    if (!OPT_IN_METHODS.includes(draft.optInMethod)) {
      throw new TypeError(`The campaign registration names an unknown opt-in method: ${draft.optInMethod}.`);
    }

    this.brandLegalName = draft.brandLegalName;
    this.ein = readOptionalText(draft, "ein");
    this.useCase = draft.useCase;
    this.description = draft.description;
    this.sampleMessages = Object.freeze([...draft.sampleMessages]);
    this.optInMethod = draft.optInMethod;
    this.optInEvidence = readOptionalText(draft, "optInEvidence");
    this.optOutKeywords = Object.freeze([...draft.optOutKeywords]);
    this.helpKeywords = Object.freeze([...draft.helpKeywords]);
    this.helpResponse = readOptionalText(draft, "helpResponse");
    this.messageFrequency = readOptionalText(draft, "messageFrequency");
    this.privacyPolicyUrl = readOptionalText(draft, "privacyPolicyUrl");
    this.privacyPolicyText = readOptionalText(draft, "privacyPolicyText");
    this.termsUrl = readOptionalText(draft, "termsUrl");
    this.messagesContainLinks = draft.messagesContainLinks;
    this.messagesContainPhoneNumbers = draft.messagesContainPhoneNumbers;
    this.ageGatedContent = draft.ageGatedContent;
    this.prohibitedContent = draft.prohibitedContent;
    Object.freeze(this);
  }
}

/**
 * Reads one optional text field. Absence is not a value: a key the draft leaves out means "not supplied" and becomes
 * null, the same as an explicit null, and any other value must be a string. Nothing is coalesced from an empty string,
 * a zero or a false, so a wrong value is never hidden behind a default.
 *
 * @param {object} draft The draft object.
 * @param {string} field The field name.
 * @returns {string|null} The text, or null when the field is absent or null.
 * @throws {TypeError} The field is present and is neither a string nor null.
 */
function readOptionalText(draft, field) {
  if (!Object.hasOwn(draft, field)) {
    return null;
  }

  const value = draft[field];
  if (value !== null && typeof value !== "string") {
    throw new TypeError(`The campaign registration ${field} must be a string or null.`);
  }
  return value;
}

/**
 * Reads a campaign registration from JSON text with the same field names the .NET `CampaignRegistrationJson.Load`
 * accepts: camelCase, the use case and the opt-in method as member names, and no unknown fields. A missing required
 * field, an unknown field and a name that is no member all throw, so a typo in a draft never silently becomes an empty
 * field.
 *
 * @param {string} json The JSON text.
 * @returns {CampaignRegistration} The registration.
 * @throws {TypeError} The text is missing or empty, the JSON is broken, or the draft is not a registration.
 */
export function parseCampaignRegistration(json) {
  if (typeof json !== "string") {
    throw new TypeError("Campaign registration JSON is required.");
  }
  if (json.trim() === "") {
    throw new TypeError("Campaign registration JSON is required.");
  }

  let draft;
  try {
    draft = JSON.parse(json);
  } catch (error) {
    logError("tendlc.parseCampaignRegistration", "The campaign registration JSON is not valid.", error);
    throw new TypeError(`The campaign registration JSON is not valid: ${error.message}`);
  }
  if (draft === null || typeof draft !== "object" || Array.isArray(draft)) {
    throw new TypeError("The campaign registration JSON holds no registration.");
  }
  return new CampaignRegistration(draft);
}

/**
 * What the 10DLC preflight found: whether the draft is ready to submit and the typed findings. `readyToSubmit` is true
 * when no finding is an error, so a warning or an info note never blocks the submission.
 */
export class TenDlcResult {
  /**
   * @param {DeliverabilityFinding[]} findings The findings, sorted deterministically.
   * @throws {TypeError} The findings are not an array.
   */
  constructor(findings) {
    if (!Array.isArray(findings)) {
      throw new TypeError("A 10DLC result needs the findings.");
    }

    this.readyToSubmit = findings.every((finding) => finding.severity !== DeliverabilitySeverity.Error);
    this.findings = Object.freeze([...findings]);
    Object.freeze(this);
  }
}

/**
 * The 10DLC campaign-registration preflight: it validates a US A2P campaign registration draft before it is submitted
 * to a registry or carrier, and returns typed findings instead of throwing for an ordinary audit outcome. The rules are
 * a data table the package ships because carrier requirements change: every rule carries the `source` that explains it
 * and the `lastVerified` date a maintainer must update after checking it again.
 *
 * Nothing is fetched and no registry is called. The preflight is offline by design, so it can run in CI and in a test
 * without a network. The table's parameters (the minimum description length, the sample limits, the shortener hosts,
 * the marketing keywords and the opt-out pattern) are read from the table, never hard-coded.
 */
export class TenDlcPreflight {
  #parameters;

  #rules;

  #optOutPattern;

  /**
   * Loads and validates a rules table. Only `load` and `loadDefault` call it.
   *
   * @param {object} table The parsed table.
   * @throws {Error} A parameter is missing or out of range, a regular expression does not compile, a rule names no
   *   severity, no source or no verified date, a code is listed twice, or a code has no check.
   */
  constructor(table) {
    const parameters = readParameters(table);
    const rules = readRules(table);

    this.#parameters = parameters;
    this.#rules = Object.freeze(rules);
    this.#optOutPattern = compile(parameters.optOutPattern, "optOutPattern");
    Object.freeze(this);
  }

  /** The number of rules the loaded table holds, enabled or not. */
  get ruleCount() {
    return this.#rules.length;
  }

  /**
   * Loads the rules table the package ships, with every rule a maintainer last re-verified.
   *
   * @returns {TenDlcPreflight} The preflight.
   * @throws {Error} The table is invalid.
   */
  static loadDefault() {
    return TenDlcPreflight.load(readFileSync(DEFAULT_TABLE, "utf8"));
  }

  /**
   * Loads a rules table from JSON. A caller can swap in a custom table, for example to disable a rule.
   *
   * @param {string} rulesJson The table JSON.
   * @returns {TenDlcPreflight} The preflight.
   * @throws {TypeError} The text is missing.
   * @throws {Error} The text is not valid JSON, names an unknown key, gives a rule no usable severity, source or
   *   verified date, lists a code twice, names a code without a check, or holds a pattern that does not compile.
   */
  static load(rulesJson) {
    if (typeof rulesJson !== "string") {
      throw new TypeError("The 10DLC rules table is required as JSON text.");
    }

    let table;
    try {
      table = JSON.parse(rulesJson);
    } catch (error) {
      logError("tendlc.load", "The 10DLC rules table is not valid JSON for this package.", error);
      throw new Error(`The 10DLC rules table is not valid JSON for this package: ${error.message}`);
    }
    if (table === null || typeof table !== "object" || Array.isArray(table)) {
      throw new Error("The 10DLC rules table is empty.");
    }
    return new TenDlcPreflight(table);
  }

  /**
   * Checks a campaign registration draft and returns the findings, sorted deterministically.
   *
   * @param {CampaignRegistration} registration The draft to check.
   * @returns {TenDlcResult} The findings and whether the draft is ready to submit. No finding is thrown: every defect
   *   is a finding.
   * @throws {TypeError} The registration is missing or not a CampaignRegistration, or a list it must supply is
   *   missing.
   */
  check(registration) {
    if (!(registration instanceof CampaignRegistration)) {
      throw new TypeError("The 10DLC preflight needs a CampaignRegistration.");
    }

    const report = new DeliverabilityReport();
    for (const rule of this.#rules) {
      if (!rule.enabled) {
        continue;
      }
      const evaluator = EVALUATORS.get(rule.code);
      evaluator(this.#parameters, this.#optOutPattern, rule, registration, report);
    }
    return new TenDlcResult(report.findings);
  }
}

/**
 * Checks a campaign registration draft with the rules table the package ships, so a caller who wants the usual answer
 * needs no preflight of its own. A custom table goes through `TenDlcPreflight.load(text)` and `check`.
 *
 * @param {CampaignRegistration} registration The draft to check.
 * @returns {TenDlcResult} The findings and whether the draft is ready to submit.
 * @throws {TypeError} The registration is missing or not a CampaignRegistration.
 */
export function checkTenDlc(registration) {
  return sharedPreflight().check(registration);
}

/** The preflight over the shipped table, built on first use and reused after that. */
let defaultPreflight = null;

/**
 * Returns the preflight over the rules table the package ships, building it once. A caller that checks many drafts must
 * not pay a file read, a JSON parse and a compile of every rule pattern on each call, so this is the one place the
 * default is built.
 *
 * @returns {TenDlcPreflight} The shared preflight.
 * @throws {Error} The shipped table is missing or invalid.
 */
function sharedPreflight() {
  if (defaultPreflight === null) {
    defaultPreflight = TenDlcPreflight.loadDefault();
  }
  return defaultPreflight;
}

/**
 * Reads and validates the parameters of a rules table.
 *
 * @param {object} table The parsed table.
 * @returns {object} The validated parameters.
 * @throws {Error} A parameter is missing or out of range.
 */
function readParameters(table) {
  const parameters = table.parameters;
  if (parameters === null || typeof parameters !== "object" || Array.isArray(parameters)) {
    throw new Error("The 10DLC rules table has no parameters.");
  }
  for (const key of Object.keys(parameters)) {
    if (!["minDescriptionLength", "minSamples", "maxSamples", "shortenerHosts", "marketingKeywords", "optOutPattern"].includes(key)) {
      throw new Error(`The 10DLC rules table has the unknown key ${key}.`);
    }
  }

  const minDescriptionLength = parameters.minDescriptionLength;
  if (!Number.isInteger(minDescriptionLength) || minDescriptionLength < 1) {
    throw new Error("The 10DLC rules table needs minDescriptionLength of 1 or more.");
  }
  const minSamples = parameters.minSamples;
  if (!Number.isInteger(minSamples) || minSamples < 1) {
    throw new Error("The 10DLC rules table needs minSamples of 1 or more.");
  }
  const maxSamples = parameters.maxSamples;
  if (!Number.isInteger(maxSamples) || maxSamples < minSamples) {
    throw new Error("The 10DLC rules table needs maxSamples of at least minSamples.");
  }

  const shortenerHosts = readTextList(parameters.shortenerHosts, "at least one shortener host", "shortener host");
  const marketingKeywords = readTextList(parameters.marketingKeywords, "at least one marketing keyword", "marketing keyword");
  const optOutPattern = typeof parameters.optOutPattern === "string" ? parameters.optOutPattern.trim() : "";
  if (optOutPattern === "") {
    throw new Error("The 10DLC rules table needs an optOutPattern.");
  }

  return Object.freeze({ minDescriptionLength, minSamples, maxSamples, shortenerHosts, marketingKeywords, optOutPattern });
}

/**
 * Reads a list of non-blank strings from the table.
 *
 * @param {unknown} value The list.
 * @param {string} needed The words that name what the table needs.
 * @param {string} noun What one entry is, for the blank-list message.
 * @returns {string[]} The trimmed entries.
 * @throws {Error} The list is not a list, is empty, or holds only blanks.
 */
function readTextList(value, needed, noun) {
  if (!Array.isArray(value) || value.length === 0) {
    throw new Error(`The 10DLC rules table needs ${needed}.`);
  }

  const entries = value.filter((entry) => typeof entry === "string" && entry.trim() !== "").map((entry) => entry.trim());
  if (entries.length === 0) {
    throw new Error(`Every ${noun} in the 10DLC rules table is blank.`);
  }
  return Object.freeze(entries);
}

/**
 * Reads and validates the rules of a table.
 *
 * @param {object} table The parsed table.
 * @returns {object[]} The validated rules, in table order.
 * @throws {Error} A rule is missing a code, names a code twice or without a check, or carries no usable severity,
 *   source or verified date.
 */
function readRules(table) {
  if (!Array.isArray(table.rules) || table.rules.length === 0) {
    throw new Error("The 10DLC rules table lists no rules.");
  }

  const rules = [];
  const seen = new Set();
  for (const file of table.rules) {
    if (file === null || typeof file !== "object" || typeof file.code !== "string" || file.code.trim() === "") {
      throw new Error("A 10DLC rule in the table has no code.");
    }

    const code = file.code.trim();
    if (seen.has(code)) {
      throw new Error(`The 10DLC rules table lists ${code} twice.`);
    }
    seen.add(code);
    if (!EVALUATORS.has(code)) {
      throw new Error(`The 10DLC rules table names ${code}, which has no check in this package.`);
    }
    if (typeof file.enabled !== "boolean") {
      throw new Error(`The 10DLC rule ${code} must say whether it is enabled.`);
    }
    if (typeof file.source !== "string" || file.source.trim() === "") {
      throw new Error(`The 10DLC rule ${code} must name its source.`);
    }

    const lastVerified = typeof file.lastVerified === "string" ? file.lastVerified.trim() : "";
    if (!/^\d{4}-\d{2}-\d{2}$/.test(lastVerified) || Number.isNaN(Date.parse(`${lastVerified}T00:00:00Z`))) {
      throw new Error(`The 10DLC rule ${code} must carry lastVerified as yyyy-MM-dd.`);
    }

    rules.push(
      Object.freeze({
        code,
        severity: parseSeverity(file.severity, code),
        enabled: file.enabled,
        source: file.source.trim(),
        lastVerified,
      }),
    );
  }
  return rules;
}

/**
 * Parses a table severity: `error`, `warning` or `info`.
 *
 * @param {unknown} value The severity text.
 * @param {string} code The rule code, for the error message.
 * @returns {"info"|"warning"|"error"} The severity.
 * @throws {Error} The value names no severity.
 */
function parseSeverity(value, code) {
  if (typeof value === "string") {
    const lower = value.trim().toLowerCase();
    if (lower === "error" || lower === "warning" || lower === "info") {
      return lower;
    }
  }
  throw new Error(`The 10DLC rule ${code} must name the severity error, warning or info.`);
}

/**
 * Compiles a table pattern.
 *
 * @param {string} pattern The pattern.
 * @param {string} name The parameter name, for the error message.
 * @returns {RegExp} The regular expression.
 * @throws {Error} The pattern does not compile.
 */
function compile(pattern, name) {
  try {
    return new RegExp(pattern, MATCH_OPTIONS);
  } catch (error) {
    logError("tendlc.load", `The 10DLC rules table has a ${name} that is not a valid regular expression.`, error);
    throw new Error(`The 10DLC rules table has a ${name} that is not a valid regular expression: ${error.message}`);
  }
}

/**
 * Adds one finding for a rule.
 *
 * @param {DeliverabilityReport} report The report the finding goes into.
 * @param {object} rule The rule that fired; its severity and source decide the finding's.
 * @param {string} message The human readable explanation.
 * @param {string} evidence The offending text; never blank.
 * @returns {void}
 */
function add(report, rule, message, evidence) {
  report.add(new DeliverabilityFinding(rule.code, rule.severity, message, evidence, rule.source));
}

/**
 * Names one sample message with its index, so a per-sample finding points at the draft line.
 *
 * @param {number} index The zero-based sample index.
 * @param {string|null} sample The sample text, or null.
 * @returns {string} `sample[<i>]: <text>`.
 */
function sampleEvidence(index, sample) {
  const text = typeof sample === "string" ? sample.trim() : "";
  return `sample[${index}]: ${text.length === 0 ? "(empty sample)" : text}`;
}

/**
 * Names every sample message with its index for a rule about the set as a whole.
 *
 * @param {string[]} samples The sample messages.
 * @returns {string} The samples joined by ` | `, or a note when there are none.
 */
function joinSamples(samples) {
  if (samples.length === 0) {
    return "(no sample messages)";
  }
  return samples.map((sample, index) => sampleEvidence(index, sample)).join(" | ");
}

/**
 * Names a keyword list, or a note when it is empty.
 *
 * @param {string[]} keywords The keywords.
 * @returns {string} The keywords joined by `, `, or a note when there are none.
 */
function joinKeywords(keywords) {
  const parts = keywords.map((keyword) => (typeof keyword === "string" ? keyword.trim() : "")).filter((keyword) => keyword.length > 0);
  return parts.length === 0 ? "(no keywords)" : parts.join(", ");
}

/**
 * Renders a brand name for a message, so a blank one still gives readable evidence.
 *
 * @param {string|null} brand The brand legal name, or null.
 * @returns {string} The trimmed brand name, or `(no brand name)`.
 */
function brandText(brand) {
  if (typeof brand !== "string" || brand.trim() === "") {
    return "(no brand name)";
  }
  return brand.trim();
}

/**
 * Tells whether a text names the brand, ignoring case.
 *
 * @param {string|null} text The text, or null.
 * @param {string|null} brand The brand legal name.
 * @returns {boolean} True when the trimmed brand appears in the text.
 */
function containsBrand(text, brand) {
  if (typeof text !== "string" || text.trim() === "" || typeof brand !== "string" || brand.trim() === "") {
    return false;
  }
  return text.toLowerCase().includes(brand.trim().toLowerCase());
}

/**
 * Tells whether a keyword list holds one exact keyword, ignoring case.
 *
 * @param {string[]} keywords The keywords.
 * @param {string} keyword The keyword to look for, for example `STOP`.
 * @returns {boolean} True when one entry equals the keyword.
 */
function hasKeyword(keywords, keyword) {
  return keywords.some((entry) => typeof entry === "string" && entry.trim().toLowerCase() === keyword.toLowerCase());
}

/**
 * Takes the first marketing keyword a text contains, ignoring case.
 *
 * @param {string|null} text The text, or null.
 * @param {string[]} marketingKeywords The marketing keywords of the table.
 * @returns {string|null} The keyword, or null when the text holds none.
 */
function marketingKeywordIn(text, marketingKeywords) {
  if (typeof text !== "string" || text.length === 0) {
    return null;
  }
  const lower = text.toLowerCase();
  for (const keyword of marketingKeywords) {
    if (lower.includes(keyword.toLowerCase())) {
      return keyword;
    }
  }
  return null;
}

/**
 * Collects the URLs of a text: every `http` or `https` URL, then every bare host with a path. A bare host inside a
 * scheme URL is part of that URL and is not collected twice.
 *
 * @param {string|null} text The text, or null.
 * @returns {string[]} The URLs in text order, without duplicate text.
 */
function urlsIn(text) {
  const urls = [];
  if (typeof text !== "string" || text.length === 0) {
    return urls;
  }

  const schemeUrls = text.match(SCHEME_URL);
  if (schemeUrls !== null) {
    for (const match of schemeUrls) {
      addUrl(urls, match);
    }
  }
  const rest = text.replace(SCHEME_URL, " ");
  const bareHosts = rest.match(BARE_HOST);
  if (bareHosts !== null) {
    for (const match of bareHosts) {
      addUrl(urls, match);
    }
  }
  return urls;
}

/**
 * Appends one URL after trimming trailing punctuation, skipping a duplicate.
 *
 * @param {string[]} urls The list to append to.
 * @param {string} value The matched text.
 * @returns {void}
 */
function addUrl(urls, value) {
  const trimmed = value.replace(/[.,;)\]}>"']+$/, "");
  if (trimmed.length === 0 || urls.includes(trimmed)) {
    return;
  }
  urls.push(trimmed);
}

/**
 * Takes the host of a URL or a bare host with a path, lower-cased.
 *
 * @param {string} url The URL.
 * @returns {string} The host without user information or port, or an empty string when it names none.
 */
function hostOf(url) {
  let rest = url;
  const scheme = rest.indexOf("://");
  if (scheme >= 0) {
    rest = rest.slice(scheme + 3);
  }
  const cut = rest.search(/[/?#]/);
  if (cut >= 0) {
    rest = rest.slice(0, cut);
  }
  const at = rest.lastIndexOf("@");
  if (at >= 0) {
    rest = rest.slice(at + 1);
  }
  const colon = rest.indexOf(":");
  if (colon >= 0) {
    rest = rest.slice(0, colon);
  }
  return rest.toLowerCase();
}

/**
 * Tells whether a host is a public URL shortener the table names.
 *
 * @param {string} host The lower-cased host.
 * @param {string[]} shortenerHosts The shortener hosts of the table.
 * @returns {boolean} True when the host equals a configured shortener host, ignoring case.
 */
function isShortener(host, shortenerHosts) {
  return shortenerHosts.some((entry) => entry.toLowerCase() === host.toLowerCase());
}

/**
 * Tells whether a text starts with the https scheme.
 *
 * @param {string} url The URL.
 * @returns {boolean} True when the trimmed URL starts with `https://`, ignoring case.
 */
function isHttps(url) {
  return url.trim().toLowerCase().startsWith("https://");
}

/**
 * Tells whether a text names a plaintext HTTP endpoint.
 *
 * @param {string} url The URL.
 * @returns {boolean} True when the trimmed URL parses and its scheme is `http`.
 */
function isHttp(url) {
  try {
    return new URL(url.trim()).protocol === "http:";
  } catch (error) {
    logWarning("tendlc.isHttp", `The URL '${url}' is not an absolute URL, so it is not treated as plaintext HTTP.`, error);
    return false;
  }
}

/**
 * Reports one policy URL that is supplied but does not use https.
 *
 * @param {DeliverabilityReport} report The report the findings go into.
 * @param {object} rule The rule that fired.
 * @param {string|null} url The URL, or null when none is supplied.
 * @param {string} label What the URL is for, for the message.
 * @returns {void}
 */
function checkPolicyUrl(report, rule, url, label) {
  if (typeof url !== "string" || url.trim() === "" || isHttps(url)) {
    return;
  }
  add(report, rule, `The ${label} URL ${url.trim()} does not use https.`, url.trim());
}

/**
 * One check: it adds zero or more findings for one rule.
 *
 * @callback RuleCheck
 * @param {object} parameters The table parameters.
 * @param {RegExp} optOutPattern The compiled opt-out pattern.
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */

/** Every rule code the package implements, keyed by code. */
const EVALUATORS = new Map([
  ["campaign.use-case-missing", (parameters, optOutPattern, rule, registration, report) => evaluateUseCaseMissing(rule, registration, report)],
  ["campaign.description-vague", (parameters, optOutPattern, rule, registration, report) => evaluateDescriptionVague(parameters, rule, registration, report)],
  ["campaign.samples-too-few", (parameters, optOutPattern, rule, registration, report) => evaluateSamplesTooFew(parameters, rule, registration, report)],
  ["campaign.samples-too-many", (parameters, optOutPattern, rule, registration, report) => evaluateSamplesTooMany(parameters, rule, registration, report)],
  ["campaign.sample-missing-brand", (parameters, optOutPattern, rule, registration, report) => evaluateSampleMissingBrand(rule, registration, report)],
  ["campaign.sample-missing-opt-out", (parameters, optOutPattern, rule, registration, report) => evaluateSampleMissingOptOut(optOutPattern, rule, registration, report)],
  ["campaign.public-shortener", (parameters, optOutPattern, rule, registration, report) => evaluatePublicShortener(parameters, rule, registration, report)],
  ["campaign.sample-use-case-mismatch", (parameters, optOutPattern, rule, registration, report) => evaluateSampleUseCaseMismatch(parameters, rule, registration, report)],
  ["campaign.links-undeclared", (parameters, optOutPattern, rule, registration, report) => evaluateLinksUndeclared(rule, registration, report)],
  ["campaign.links-not-in-samples", (parameters, optOutPattern, rule, registration, report) => evaluateLinksNotInSamples(rule, registration, report)],
  ["campaign.opt-in-unproven", (parameters, optOutPattern, rule, registration, report) => evaluateOptInUnproven(rule, registration, report)],
  ["campaign.opt-out-keywords", (parameters, optOutPattern, rule, registration, report) => evaluateOptOutKeywords(rule, registration, report)],
  ["campaign.help-missing", (parameters, optOutPattern, rule, registration, report) => evaluateHelpMissing(rule, registration, report)],
  ["campaign.frequency-missing", (parameters, optOutPattern, rule, registration, report) => evaluateFrequencyMissing(rule, registration, report)],
  ["campaign.privacy-missing", (parameters, optOutPattern, rule, registration, report) => evaluatePrivacyMissing(rule, registration, report)],
  ["campaign.url-not-https", (parameters, optOutPattern, rule, registration, report) => evaluateUrlNotHttps(rule, registration, report)],
  ["campaign.privacy-no-sms-statement", (parameters, optOutPattern, rule, registration, report) => evaluatePrivacyNoSmsStatement(rule, registration, report)],
  ["campaign.privacy-text-not-supplied", (parameters, optOutPattern, rule, registration, report) => evaluatePrivacyTextNotSupplied(rule, registration, report)],
  ["campaign.terms-missing", (parameters, optOutPattern, rule, registration, report) => evaluateTermsMissing(rule, registration, report)],
  ["campaign.charity-needs-ein", (parameters, optOutPattern, rule, registration, report) => evaluateCharityNeedsEin(rule, registration, report)],
  ["campaign.prohibited-content", (parameters, optOutPattern, rule, registration, report) => evaluateProhibitedContent(rule, registration, report)],
  ["campaign.age-gated", (parameters, optOutPattern, rule, registration, report) => evaluateAgeGated(rule, registration, report)],
]);

/**
 * Reports a draft that names no use case.
 *
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluateUseCaseMissing(rule, registration, report) {
  if (registration.useCase !== CampaignUseCase.None) {
    return;
  }
  add(
    report,
    rule,
    "The registration declares no campaign use case, and The Campaign Registry rejects a campaign that does not name one.",
    "use case: None",
  );
}

/**
 * Reports a description that is too short or that never names the brand.
 *
 * @param {object} parameters The table parameters.
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluateDescriptionVague(parameters, rule, registration, report) {
  const description = typeof registration.description === "string" ? registration.description.trim() : "";
  const evidence = description.length === 0 ? "(no description)" : description;
  if (description.length < parameters.minDescriptionLength) {
    add(
      report,
      rule,
      `The campaign description is shorter than ${parameters.minDescriptionLength} characters, which a reviewer treats as vague.`,
      evidence,
    );
    return;
  }
  if (!containsBrand(description, registration.brandLegalName)) {
    add(
      report,
      rule,
      `The campaign description never names the brand ${brandText(registration.brandLegalName)}, so a reviewer cannot tie the campaign to the brand.`,
      evidence,
    );
  }
}

/**
 * Reports fewer sample messages than the table's minimum.
 *
 * @param {object} parameters The table parameters.
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluateSamplesTooFew(parameters, rule, registration, report) {
  const count = registration.sampleMessages.length;
  if (count >= parameters.minSamples) {
    return;
  }
  add(
    report,
    rule,
    `The registration supplies ${count} sample messages and a registry asks for at least ${parameters.minSamples}.`,
    `sample messages: ${count}`,
  );
}

/**
 * Reports more sample messages than the table's maximum.
 *
 * @param {object} parameters The table parameters.
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluateSamplesTooMany(parameters, rule, registration, report) {
  const count = registration.sampleMessages.length;
  if (count <= parameters.maxSamples) {
    return;
  }
  add(
    report,
    rule,
    `The registration supplies ${count} sample messages and a registry asks for no more than ${parameters.maxSamples}.`,
    `sample messages: ${count}`,
  );
}

/**
 * Reports each sample message that never names the brand.
 *
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluateSampleMissingBrand(rule, registration, report) {
  registration.sampleMessages.forEach((sample, index) => {
    if (containsBrand(sample, registration.brandLegalName)) {
      return;
    }
    add(
      report,
      rule,
      `Sample message ${index} never names the brand ${brandText(registration.brandLegalName)}.`,
      sampleEvidence(index, sample),
    );
  });
}

/**
 * Reports a draft whose sample messages never show the opt-out wording.
 *
 * @param {RegExp} optOutPattern The compiled opt-out pattern.
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluateSampleMissingOptOut(optOutPattern, rule, registration, report) {
  for (const sample of registration.sampleMessages) {
    if (typeof sample === "string" && optOutPattern.test(sample)) {
      return;
    }
  }
  add(
    report,
    rule,
    "No sample message tells the recipient how to opt out, and carriers require opt-out wording in every sample.",
    joinSamples(registration.sampleMessages),
  );
}

/**
 * Reports a sample message that links through a public URL shortener.
 *
 * @param {object} parameters The table parameters.
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluatePublicShortener(parameters, rule, registration, report) {
  registration.sampleMessages.forEach((sample, index) => {
    const urls = urlsIn(sample);
    const reported = new Set();
    for (const url of urls) {
      const host = hostOf(url);
      if (host.length === 0 || !isShortener(host, parameters.shortenerHosts) || reported.has(host)) {
        continue;
      }
      reported.add(host);
      add(
        report,
        rule,
        `Sample message ${index} links through the public URL shortener ${host}, which carriers and registries treat as a link they cannot inspect.`,
        sampleEvidence(index, url),
      );
    }
  });
}

/**
 * Reports a marketing phrase in a sample of a use case that is not a marketing use case.
 *
 * @param {object} parameters The table parameters.
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluateSampleUseCaseMismatch(parameters, rule, registration, report) {
  const useCase = registration.useCase;
  if (useCase === CampaignUseCase.Marketing || useCase === CampaignUseCase.Mixed || useCase === CampaignUseCase.LowVolumeMixed) {
    return;
  }

  registration.sampleMessages.forEach((sample, index) => {
    const keyword = marketingKeywordIn(sample, parameters.marketingKeywords);
    if (keyword === null) {
      return;
    }
    add(
      report,
      rule,
      `Sample message ${index} contains the marketing phrase "${keyword}" and the registration declares the ${useCase} use case.`,
      sampleEvidence(index, sample),
    );
  });
}

/**
 * Reports a URL in a sample when the draft says its messages contain no links.
 *
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluateLinksUndeclared(rule, registration, report) {
  if (registration.messagesContainLinks) {
    return;
  }
  registration.sampleMessages.forEach((sample, index) => {
    const urls = urlsIn(sample);
    if (urls.length === 0) {
      return;
    }
    add(
      report,
      rule,
      `Sample message ${index} contains the URL ${urls[0]} and the registration says its messages contain no links.`,
      sampleEvidence(index, urls[0]),
    );
  });
}

/**
 * Reports a draft that declares links when no sample message has one.
 *
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluateLinksNotInSamples(rule, registration, report) {
  if (!registration.messagesContainLinks) {
    return;
  }
  for (const sample of registration.sampleMessages) {
    if (urlsIn(sample).length > 0) {
      return;
    }
  }
  add(
    report,
    rule,
    "The registration says its messages contain links, and no sample message has a URL.",
    joinSamples(registration.sampleMessages),
  );
}

/**
 * Reports opt-in that is implied or spoken with no written evidence, or no method at all.
 *
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluateOptInUnproven(rule, registration, report) {
  if (registration.optInMethod === OptInMethod.None) {
    add(
      report,
      rule,
      "The registration names no opt-in method, and a carrier needs a stored record that the recipient agreed.",
      "opt-in method: None",
    );
    return;
  }
  if (registration.optInMethod !== OptInMethod.Verbal && registration.optInMethod !== OptInMethod.Other) {
    return;
  }
  if (typeof registration.optInEvidence === "string" && registration.optInEvidence.trim() !== "") {
    return;
  }
  add(
    report,
    rule,
    `The registration describes opt-in as ${registration.optInMethod} and supplies no written evidence, which a carrier cannot audit.`,
    `opt-in method: ${registration.optInMethod}`,
  );
}

/**
 * Reports an opt-out keyword list without STOP.
 *
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluateOptOutKeywords(rule, registration, report) {
  if (hasKeyword(registration.optOutKeywords, "STOP")) {
    return;
  }
  add(
    report,
    rule,
    "The opt-out keywords do not include STOP, and carriers require STOP for every campaign.",
    joinKeywords(registration.optOutKeywords),
  );
}

/**
 * Reports a help keyword list without HELP, or a help response that is missing or never names the brand.
 *
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluateHelpMissing(rule, registration, report) {
  const hasHelp = hasKeyword(registration.helpKeywords, "HELP");
  const hasResponse = typeof registration.helpResponse === "string" && registration.helpResponse.trim() !== "";
  if (hasHelp && hasResponse && containsBrand(registration.helpResponse, registration.brandLegalName)) {
    return;
  }
  if (!hasHelp) {
    add(
      report,
      rule,
      "The help keywords do not include HELP, and carriers require HELP for every campaign.",
      joinKeywords(registration.helpKeywords),
    );
    return;
  }
  const response = hasResponse ? registration.helpResponse.trim() : "(no help response)";
  if (!hasResponse) {
    add(
      report,
      rule,
      "The registration supplies no help response text, and a carrier asks for the message HELP returns.",
      response,
    );
    return;
  }
  add(
    report,
    rule,
    `The help response never names the brand ${brandText(registration.brandLegalName)}, so a recipient cannot tell who is texting.`,
    response,
  );
}

/**
 * Reports a draft that does not state the message frequency.
 *
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluateFrequencyMissing(rule, registration, report) {
  if (typeof registration.messageFrequency === "string" && registration.messageFrequency.trim() !== "") {
    return;
  }
  add(
    report,
    rule,
    "The registration does not state the message frequency, and carriers reject a campaign without it.",
    "(no message frequency)",
  );
}

/**
 * Reports a draft with no privacy policy URL.
 *
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluatePrivacyMissing(rule, registration, report) {
  if (typeof registration.privacyPolicyUrl === "string" && registration.privacyPolicyUrl.trim() !== "") {
    return;
  }
  add(
    report,
    rule,
    "The registration has no privacy policy URL, and a registry rejects a campaign without one.",
    "(no privacy policy URL)",
  );
}

/**
 * Reports the policy, terms and opt-in URLs that do not use https.
 *
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluateUrlNotHttps(rule, registration, report) {
  checkPolicyUrl(report, rule, registration.privacyPolicyUrl, "privacy policy");
  checkPolicyUrl(report, rule, registration.termsUrl, "terms");

  for (const url of urlsIn(registration.optInEvidence)) {
    if (!isHttp(url)) {
      continue;
    }
    add(report, rule, `The opt-in evidence links to ${url}, which does not use https.`, url);
  }
}

/**
 * Reports supplied privacy policy text that lacks the SMS data-sharing statement.
 *
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluatePrivacyNoSmsStatement(rule, registration, report) {
  if (typeof registration.privacyPolicyText !== "string" || registration.privacyPolicyText.trim() === "") {
    return;
  }
  const text = registration.privacyPolicyText.trim();
  if (PRIVACY_STATEMENT.test(text) || PRIVACY_STATEMENT_SWAPPED.test(text)) {
    return;
  }
  add(
    report,
    rule,
    "The privacy policy text does not state that mobile information is not shared with third parties for marketing, which a carrier asks for.",
    text,
  );
}

/**
 * Notes that no privacy policy text was supplied, so the SMS statement could not be checked.
 *
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluatePrivacyTextNotSupplied(rule, registration, report) {
  if (typeof registration.privacyPolicyText === "string" && registration.privacyPolicyText.trim() !== "") {
    return;
  }
  add(
    report,
    rule,
    "The caller supplied no privacy policy text, so the SMS data-sharing statement was not checked.",
    "(no privacy policy text)",
  );
}

/**
 * Reports a draft with no terms URL.
 *
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluateTermsMissing(rule, registration, report) {
  if (typeof registration.termsUrl === "string" && registration.termsUrl.trim() !== "") {
    return;
  }
  add(
    report,
    rule,
    "The registration has no terms of service URL, which a registry asks for next to the privacy policy.",
    "(no terms URL)",
  );
}

/**
 * Reports a charity registration without an EIN.
 *
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluateCharityNeedsEin(rule, registration, report) {
  if (registration.useCase !== CampaignUseCase.Charity || (typeof registration.ein === "string" && registration.ein.trim() !== "")) {
    return;
  }
  add(
    report,
    rule,
    "The registration declares the Charity use case and supplies no EIN, which a registry asks for to confirm the nonprofit.",
    "use case: Charity, EIN: (none)",
  );
}

/**
 * Reports a draft that flags prohibited content.
 *
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluateProhibitedContent(rule, registration, report) {
  if (!registration.prohibitedContent) {
    return;
  }
  add(
    report,
    rule,
    "The registration flags prohibited content: sex, hate, alcohol, firearms or tobacco, which carriers do not allow in A2P messages.",
    "prohibited content flag: true",
  );
}

/**
 * Reports a draft that flags age-gated content.
 *
 * @param {object} rule The rule that fired.
 * @param {CampaignRegistration} registration The draft.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {void}
 */
function evaluateAgeGated(rule, registration, report) {
  if (!registration.ageGatedContent) {
    return;
  }
  add(
    report,
    rule,
    "The registration flags age-gated content, which a carrier reviews by hand and may refuse for an A2P campaign.",
    "age-gated content flag: true",
  );
}
