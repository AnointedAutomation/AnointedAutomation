// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { readFileSync } from "node:fs";
import { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "./finding.js";
import { logWarning } from "./logging.js";

const DEFAULT_TABLE_URL = new URL("../data/tendlc-rules.json", import.meta.url);

const RULE_FIELDS = Object.freeze(["code", "severity", "enabled", "source", "lastVerified"]);
const PARAMETER_FIELDS = Object.freeze([
  "minDescriptionLength",
  "minSamples",
  "maxSamples",
  "shortenerHosts",
  "marketingKeywords",
  "optOutPattern",
]);
const TABLE_FIELDS = Object.freeze(["parameters", "rules"]);

/**
 * The campaign use case a US A2P 10DLC registration declares, with The Campaign Registry's names. The values are the
 * .NET member names, because both stacks read the same JSON fixture, where a use case is written by name.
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
 * How a recipient agreed to receive the campaign's text messages. `None` means the registration names no method.
 * `Verbal` and `Other` need written evidence, because a carrier cannot audit a spoken consent on its own.
 */
export const OptInMethod = Object.freeze({
  None: "None",
  WebForm: "WebForm",
  Keyword: "Keyword",
  PaperForm: "PaperForm",
  Verbal: "Verbal",
  Other: "Other",
});

/**
 * The 10DLC campaign-registration preflight: it validates a US A2P campaign registration draft before it is submitted
 * to a registry or carrier, and returns typed findings instead of throwing for an ordinary audit outcome. The rules are
 * a data table, `data/tendlc-rules.json`, the same file the .NET package embeds, because carrier requirements change:
 * every rule carries the `source` that explains it and the `lastVerified` date a maintainer must update after checking
 * it again. Nothing is fetched and no registry is called.
 *
 * @param {object} registration The campaign registration draft, in the camelCase JSON shape.
 * @param {{rulesJson?: string, rules?: object}} [options] An alternative table, so a rule can be disabled.
 * @returns {{readyToSubmit: boolean, findings: readonly DeliverabilityFinding[]}} The findings, sorted
 *   deterministically, and whether the draft is ready to submit.
 * @throws {TypeError} The registration is missing, a list it must supply is missing, or the rules table is invalid.
 */
export function checkTenDlc(registration, options) {
  if (registration === null || typeof registration !== "object" || Array.isArray(registration)) {
    throw new TypeError("A campaign registration object is required.");
  }
  if (!Array.isArray(registration.sampleMessages)) {
    throw new TypeError("The campaign registration must supply sample messages.");
  }
  if (!Array.isArray(registration.optOutKeywords)) {
    throw new TypeError("The campaign registration must supply opt-out keywords.");
  }
  if (!Array.isArray(registration.helpKeywords)) {
    throw new TypeError("The campaign registration must supply help keywords.");
  }

  const table = loadTable(options);
  const report = new DeliverabilityReport();
  const preflight = new Preflight(table);

  for (const rule of table.rules) {
    if (!rule.enabled) {
      continue;
    }
    const evaluator = EVALUATORS[rule.code];
    evaluator(preflight, rule, registration, report);
  }

  return Object.freeze({
    readyToSubmit: report.errorCount === 0,
    findings: Object.freeze([...report.findings]),
  });
}

/**
 * Loads and validates a rules table from JSON, so a caller can inspect it or use it in another run.
 *
 * @param {string} rulesJson The table JSON.
 * @returns {{parameters: object, rules: readonly object[]}} The validated table.
 * @throws {TypeError} The text is not valid JSON, or a parameter or a rule is missing or out of range.
 */
export function loadTenDlcRules(rulesJson) {
  if (typeof rulesJson !== "string") {
    throw new TypeError("The 10DLC rules table must be a JSON string.");
  }

  let parsed;
  try {
    parsed = JSON.parse(rulesJson);
  } catch (error) {
    logWarning("The 10DLC rules table is not valid JSON.", error);
    throw new TypeError(`The 10DLC rules table is not valid JSON for this package: ${error.message}`, { cause: error });
  }

  return validateTable(parsed);
}

const REGISTRATION_FIELDS = Object.freeze([
  "brandLegalName",
  "ein",
  "useCase",
  "description",
  "sampleMessages",
  "optInMethod",
  "optInEvidence",
  "optOutKeywords",
  "helpKeywords",
  "helpResponse",
  "messageFrequency",
  "privacyPolicyUrl",
  "privacyPolicyText",
  "termsUrl",
  "messagesContainLinks",
  "messagesContainPhoneNumbers",
  "ageGatedContent",
  "prohibitedContent",
]);

const REQUIRED_REGISTRATION_FIELDS = Object.freeze([
  "brandLegalName",
  "useCase",
  "description",
  "sampleMessages",
  "optInMethod",
  "optOutKeywords",
  "helpKeywords",
  "messagesContainLinks",
  "messagesContainPhoneNumbers",
  "ageGatedContent",
  "prohibitedContent",
]);

/**
 * Reads a campaign registration from JSON with the same field names the .NET `CampaignRegistrationJson.Load` reads:
 * camelCase, use case and opt-in method as member names, and no unknown fields. A missing required field, an unknown
 * field and a value that names no enum member all throw, so a typo in a draft never silently becomes an empty field.
 *
 * @param {string} json The JSON text.
 * @returns {CampaignRegistration} The registration, frozen.
 * @throws {TypeError} The text is not a string, is empty, is not valid JSON, names an unknown field, leaves out a
 *   required field, or names no use case or opt-in method.
 */
export function loadCampaignRegistration(json) {
  const parsed = parseCampaignRegistrationJson(json);
  validateRegistrationShape(parsed);
  validateRegistrationFieldTypes(parsed);
  validateRegistrationEnums(parsed);
  return Object.freeze({ ...parsed });
}

/**
 * Checks that a value is a plain JSON object.
 *
 * @param {unknown} value The candidate value.
 * @returns {boolean} True when it is non-null, an object and not an array.
 */
function isPlainObject(value) {
  return value !== null && typeof value === "object" && !Array.isArray(value);
}

/**
 * Parses the campaign registration JSON text.
 *
 * @param {string} json The JSON text.
 * @returns {unknown} The parsed value.
 * @throws {TypeError} The text is missing or is not valid JSON.
 */
function parseCampaignRegistrationJson(json) {
  if (typeof json !== "string" || json.trim() === "") {
    throw new TypeError("Campaign registration JSON is required.");
  }

  try {
    return JSON.parse(json);
  } catch (error) {
    logWarning("The campaign registration JSON is not valid JSON.", error);
    throw new TypeError(`The campaign registration JSON is not valid JSON: ${error.message}`, { cause: error });
  }
}

/**
 * Checks the registration object, its unknown fields and its required fields.
 *
 * @param {unknown} parsed The parsed registration.
 * @returns {void}
 * @throws {TypeError} The value is not an object, names an unknown field or leaves out a required field.
 */
function validateRegistrationShape(parsed) {
  if (!isPlainObject(parsed)) {
    throw new TypeError("The campaign registration JSON holds no registration.");
  }
  for (const name of Object.keys(parsed)) {
    if (!REGISTRATION_FIELDS.includes(name)) {
      throw new TypeError(`The campaign registration JSON has the unknown field ${name}.`);
    }
  }
  for (const name of REQUIRED_REGISTRATION_FIELDS) {
    if (!Object.hasOwn(parsed, name)) {
      throw new TypeError(`The campaign registration JSON needs ${name}.`);
    }
  }
}

/**
 * Checks the registration field types, the way System.Text.Json does for the .NET loader: a string "false" is not a
 * boolean, so a draft never loads on data the checks would read wrong.
 *
 * @param {object} parsed The parsed registration.
 * @returns {void}
 * @throws {TypeError} A field has the wrong type.
 */
function validateRegistrationFieldTypes(parsed) {
  for (const name of ["brandLegalName", "description", "useCase", "optInMethod"]) {
    requireString(parsed, name);
  }
  for (const name of ["ein", "optInEvidence", "helpResponse", "messageFrequency", "privacyPolicyUrl", "privacyPolicyText", "termsUrl"]) {
    optionalString(parsed, name);
  }
  for (const name of ["sampleMessages", "optOutKeywords", "helpKeywords"]) {
    requireStringList(parsed, name);
  }
  for (const name of ["messagesContainLinks", "messagesContainPhoneNumbers", "ageGatedContent", "prohibitedContent"]) {
    requireBoolean(parsed, name);
  }
}

/**
 * Checks that the registration names known use case and opt-in method members.
 *
 * @param {object} parsed The parsed registration.
 * @returns {void}
 * @throws {TypeError} The use case or opt-in method names no member.
 */
function validateRegistrationEnums(parsed) {
  if (!Object.values(CampaignUseCase).includes(parsed.useCase)) {
    throw new TypeError(`The campaign registration JSON names no campaign use case: ${parsed.useCase}.`);
  }
  if (!Object.values(OptInMethod).includes(parsed.optInMethod)) {
    throw new TypeError(`The campaign registration JSON names no opt-in method: ${parsed.optInMethod}.`);
  }
}

/**
 * Checks that a required field is a string.
 *
 * @param {object} registration The parsed registration.
 * @param {string} name The field.
 * @returns {void}
 * @throws {TypeError} The value is not a string.
 */
function requireString(registration, name) {
  if (typeof registration[name] !== "string") {
    throw new TypeError(`The campaign registration JSON needs ${name} as a string.`);
  }
}

/**
 * Checks that an optional field is a string or null.
 *
 * @param {object} registration The parsed registration.
 * @param {string} name The field.
 * @returns {void}
 * @throws {TypeError} The value is neither a string nor null.
 */
function optionalString(registration, name) {
  const value = registration[name];
  if (value !== undefined && value !== null && typeof value !== "string") {
    throw new TypeError(`The campaign registration JSON needs ${name} as a string or null.`);
  }
}

/**
 * Checks that a field is an array of strings.
 *
 * @param {object} registration The parsed registration.
 * @param {string} name The field.
 * @returns {void}
 * @throws {TypeError} The value is not an array of strings.
 */
function requireStringList(registration, name) {
  const value = registration[name];
  if (!Array.isArray(value) || value.some((entry) => typeof entry !== "string")) {
    throw new TypeError(`The campaign registration JSON needs ${name} as a list of strings.`);
  }
}

/**
 * Checks that a field is a boolean.
 *
 * @param {object} registration The parsed registration.
 * @param {string} name The field.
 * @returns {void}
 * @throws {TypeError} The value is not a boolean.
 */
function requireBoolean(registration, name) {
  if (typeof registration[name] !== "boolean") {
    throw new TypeError(`The campaign registration JSON needs ${name} as a boolean.`);
  }
}

/**
 * Reads the table shipped in this package.
 *
 * @returns {string} The table text.
 */
export function readDefaultTenDlcRulesJson() {
  return readFileSync(DEFAULT_TABLE_URL, "utf8");
}

/**
 * Chooses the table for a run: the caller's text, the caller's table, or the one shipped here.
 *
 * @param {{rulesJson?: string, rules?: object}|undefined} options The options.
 * @returns {{parameters: object, rules: readonly object[]}} The table.
 */
function loadTable(options) {
  if (options === undefined) {
    return validateTable(JSON.parse(readDefaultTenDlcRulesJson()));
  }
  if (options === null || typeof options !== "object" || Array.isArray(options)) {
    throw new TypeError("The 10DLC options are an object.");
  }
  if (options.rules !== undefined) {
    return validateTable(options.rules);
  }
  if (options.rulesJson !== undefined) {
    return loadTenDlcRules(options.rulesJson);
  }
  return validateTable(JSON.parse(readDefaultTenDlcRulesJson()));
}

/**
 * Validates a parsed table: the parameters and the rules, with every value in range.
 *
 * @param {unknown} table The parsed table.
 * @returns {{parameters: object, rules: readonly object[]}} The table.
 * @throws {TypeError} A parameter is missing or out of range, or a rule is unknown or incomplete.
 */
function validateTable(table) {
  if (!isPlainObject(table)) {
    throw new TypeError("The 10DLC rules table must be a JSON object.");
  }
  rejectUnknownFields(table, TABLE_FIELDS, "field");

  const parameters = validateParameters(table.parameters);
  const rules = validateRules(table.rules);
  return Object.freeze({ parameters, rules: Object.freeze(rules) });
}

/**
 * Rejects any field name that is not in the allowed list.
 *
 * @param {object} object The object whose keys are checked.
 * @param {readonly string[]} allowed The allowed field names.
 * @param {string} label The noun used in the error message.
 * @returns {void}
 * @throws {TypeError} An unknown field is present.
 */
function rejectUnknownFields(object, allowed, label) {
  for (const name of Object.keys(object)) {
    if (!allowed.includes(name)) {
      throw new TypeError(`The 10DLC rules table has the unknown ${label} ${name}.`);
    }
  }
}

/**
 * Validates the rule entries of a table.
 *
 * @param {unknown} value The parsed rules.
 * @returns {readonly object[]} The frozen rules.
 * @throws {TypeError} The rules are missing, empty or invalid.
 */
function validateRules(value) {
  if (!Array.isArray(value) || value.length === 0) {
    throw new TypeError("The 10DLC rules table lists no rules.");
  }
  const rules = [];
  const seen = new Set();
  for (const file of value) {
    rules.push(validateRule(file, seen));
  }
  return rules;
}

/**
 * Validates one rule entry and freezes it.
 *
 * @param {unknown} file The parsed rule.
 * @param {Set<string>} seen The codes already listed.
 * @returns {object} The frozen rule.
 * @throws {TypeError} The rule has an unknown field, a missing code, a duplicate code, no check or an invalid value.
 */
function validateRule(file, seen) {
  if (!isPlainObject(file)) {
    throw new TypeError("A 10DLC rule in the table must be an object.");
  }
  rejectUnknownFields(file, RULE_FIELDS, "rule field");

  const code = requireRuleCode(file);
  if (seen.has(code)) {
    throw new TypeError(`The 10DLC rules table lists ${code} twice.`);
  }
  seen.add(code);
  if (!Object.hasOwn(EVALUATORS, code)) {
    throw new TypeError(`The 10DLC rules table names ${code}, which has no check in this package.`);
  }
  const lastVerified = validateRuleDetails(file, code);

  return Object.freeze({
    code,
    severity: parseSeverity(file.severity, code),
    enabled: file.enabled,
    source: file.source.trim(),
    lastVerified,
  });
}

/**
 * Reads the non-empty rule code.
 *
 * @param {object} file The parsed rule.
 * @returns {string} The trimmed code.
 * @throws {TypeError} The code is missing or blank.
 */
function requireRuleCode(file) {
  if (typeof file.code !== "string" || file.code.trim() === "") {
    throw new TypeError("A 10DLC rule in the table has no code.");
  }
  return file.code.trim();
}

/**
 * Checks the rule's enabled flag, source and lastVerified date.
 *
 * @param {object} file The parsed rule.
 * @param {string} code The rule code, for the error message.
 * @returns {string} The trimmed lastVerified date.
 * @throws {TypeError} A rule detail is missing or out of range.
 */
function validateRuleDetails(file, code) {
  if (typeof file.enabled !== "boolean") {
    throw new TypeError(`The 10DLC rule ${code} must say whether it is enabled.`);
  }
  if (typeof file.source !== "string" || file.source.trim() === "") {
    throw new TypeError(`The 10DLC rule ${code} must name its source.`);
  }
  return requireLastVerified(file, code);
}

/**
 * Reads the lastVerified date of a rule.
 *
 * @param {object} file The parsed rule.
 * @param {string} code The rule code, for the error message.
 * @returns {string} The trimmed yyyy-MM-dd date.
 * @throws {TypeError} The date is missing or not a real yyyy-MM-dd date.
 */
function requireLastVerified(file, code) {
  const lastVerified = typeof file.lastVerified === "string" ? file.lastVerified.trim() : "";
  if (!/^\d{4}-\d{2}-\d{2}$/.test(lastVerified) || Number.isNaN(Date.parse(`${lastVerified}T00:00:00Z`))) {
    throw new TypeError(`The 10DLC rule ${code} must carry lastVerified as yyyy-MM-dd.`);
  }
  return lastVerified;
}

/**
 * Validates the table parameters, so no check reads a missing value.
 *
 * @param {unknown} parameters The parsed parameters.
 * @returns {object} The checked parameters.
 * @throws {TypeError} A parameter is missing or out of range.
 */
function validateParameters(parameters) {
  if (!isPlainObject(parameters)) {
    throw new TypeError("The 10DLC rules table has no parameters.");
  }
  rejectUnknownFields(parameters, PARAMETER_FIELDS, "parameter");

  let minDescriptionLength;
  let minSamples;
  let maxSamples;
  let shortenerHosts;
  let marketingKeywords;
  let optOutPattern;
  let optOut;

  minDescriptionLength = requireIntegerAtLeast(
    parameters,
    "minDescriptionLength",
    1,
    "The 10DLC rules table needs minDescriptionLength of 1 or more.",
  );
  minSamples = requireIntegerAtLeast(
    parameters,
    "minSamples",
    1,
    "The 10DLC rules table needs minSamples of 1 or more.",
  );
  maxSamples = requireIntegerAtLeast(
    parameters,
    "maxSamples",
    minSamples,
    "The 10DLC rules table needs maxSamples of at least minSamples.",
  );
  shortenerHosts = requireCleanList(
    parameters,
    "shortenerHosts",
    "The 10DLC rules table needs at least one shortener host.",
  );
  marketingKeywords = requireCleanList(
    parameters,
    "marketingKeywords",
    "The 10DLC rules table needs at least one marketing keyword.",
  );
  optOutPattern = requireOptOutPattern(parameters.optOutPattern);
  optOut = compileOptOutPattern(optOutPattern);

  return Object.freeze({
    minDescriptionLength,
    minSamples,
    maxSamples,
    shortenerHosts: Object.freeze(shortenerHosts),
    marketingKeywords: Object.freeze(marketingKeywords),
    optOutPattern,
    optOut,
  });
}

/**
 * Reads an integer parameter and checks it is at least a minimum.
 *
 * @param {object} parameters The parsed parameters.
 * @param {string} name The parameter name.
 * @param {number} minimum The smallest allowed value.
 * @param {string} message The error message.
 * @returns {number} The value.
 * @throws {TypeError} The value is not an integer or is below the minimum.
 */
function requireIntegerAtLeast(parameters, name, minimum, message) {
  const value = parameters[name];
  if (!Number.isInteger(value) || value < minimum) {
    throw new TypeError(message);
  }
  return value;
}

/**
 * Reads and cleans a string list parameter, requiring at least one entry.
 *
 * @param {object} parameters The parsed parameters.
 * @param {string} name The parameter name.
 * @param {string} message The error message.
 * @returns {string[]} The cleaned entries.
 * @throws {TypeError} The list is missing or empty after cleaning.
 */
function requireCleanList(parameters, name, message) {
  const entries = cleanList(parameters[name]);
  if (entries.length === 0) {
    throw new TypeError(message);
  }
  return entries;
}

/**
 * Reads the non-empty opt-out pattern text.
 *
 * @param {unknown} value The pattern value.
 * @returns {string} The trimmed pattern.
 * @throws {TypeError} The pattern is missing or blank.
 */
function requireOptOutPattern(value) {
  if (typeof value !== "string" || value.trim() === "") {
    throw new TypeError("The 10DLC rules table needs an optOutPattern.");
  }
  return value.trim();
}

/**
 * Compiles the opt-out pattern case-insensitively.
 *
 * @param {string} pattern The trimmed pattern.
 * @returns {RegExp} The compiled expression.
 * @throws {TypeError} The text is not a valid regular expression.
 */
function compileOptOutPattern(pattern) {
  try {
    return new RegExp(pattern, "i");
  } catch (error) {
    logWarning("The 10DLC rules table has an optOutPattern that is not a valid regular expression.", error);
    throw new TypeError(
      `The 10DLC rules table has an optOutPattern that is not a valid regular expression: ${error.message}`,
      { cause: error },
    );
  }
}

/**
 * Trims a string list and drops blank entries.
 *
 * @param {unknown} value The list.
 * @returns {string[]} The entries.
 */
function cleanList(value) {
  if (!Array.isArray(value)) {
    return [];
  }
  const entries = [];
  for (const entry of value) {
    const text = typeof entry === "string" ? entry.trim() : "";
    if (text.length > 0) {
      entries.push(text);
    }
  }
  return entries;
}

/**
 * Parses a table severity: `error`, `warning` or `info`.
 *
 * @param {unknown} value The severity text.
 * @param {string} code The rule code, for the error message.
 * @returns {string} The severity.
 * @throws {TypeError} The value names no severity.
 */
function parseSeverity(value, code) {
  if (typeof value === "string") {
    const lower = value.trim().toLowerCase();
    if (lower === "error") {
      return DeliverabilitySeverity.Error;
    }
    if (lower === "warning") {
      return DeliverabilitySeverity.Warning;
    }
    if (lower === "info") {
      return DeliverabilitySeverity.Info;
    }
  }
  throw new TypeError(`The 10DLC rule ${code} must name the severity error, warning or info.`);
}

/** The loaded table parameters and the regular expressions every check reads. */
class Preflight {
  #parameters;
  #schemeUrl = /\bhttps?:\/\/[^\s]+/gi;
  #bareHost = /\b[a-z0-9-]+(\.[a-z0-9-]+)+\/[^\s]*/gi;
  #privacyStatement = /(mobile|phone|sms|text).{0,80}\b(not|never)\b.{0,40}\b(share|shared|sold|sell)/i;
  #privacyStatementSwapped = /\b(share|shared|sold|sell)\b.{0,40}\b(not|never)\b.{0,80}(mobile|phone|sms|text)/i;

  /**
   * @param {{parameters: object, rules: readonly object[]}} table The validated table.
   */
  constructor(table) {
    this.#parameters = table.parameters;
  }

  /** The table parameters. */
  get parameters() {
    return this.#parameters;
  }

  /** The opt-out regular expression. */
  get optOut() {
    return this.#parameters.optOut;
  }

  /** The privacy statement regular expression. */
  get privacyStatement() {
    return this.#privacyStatement;
  }

  /** The swapped privacy statement regular expression. */
  get privacyStatementSwapped() {
    return this.#privacyStatementSwapped;
  }

  /**
   * Takes the first marketing keyword a text contains, ignoring case.
   *
   * @param {string|null} text The text.
   * @returns {string|null} The keyword, or null when the text holds none.
   */
  marketingKeywordIn(text) {
    if (typeof text !== "string" || text.length === 0) {
      return null;
    }
    for (const keyword of this.#parameters.marketingKeywords) {
      if (text.toLowerCase().includes(keyword.toLowerCase())) {
        return keyword;
      }
    }
    return null;
  }

  /**
   * Collects the URLs of a text: every http or https URL, then every bare host with a path.
   *
   * @param {string|null} text The text.
   * @returns {string[]} The URLs in text order, without duplicate text.
   */
  urlsIn(text) {
    const urls = [];
    if (typeof text !== "string" || text.length === 0) {
      return urls;
    }

    for (const match of text.matchAll(this.#schemeUrl)) {
      addUrl(urls, match[0]);
    }
    const rest = text.replace(this.#schemeUrl, " ");
    for (const match of rest.matchAll(this.#bareHost)) {
      addUrl(urls, match[0]);
    }
    return urls;
  }

  /**
   * Tells whether a host is a public URL shortener the table names.
   *
   * @param {string} host The lower-cased host.
   * @returns {boolean} True when the host equals a configured shortener host.
   */
  isShortener(host) {
    return this.#parameters.shortenerHosts.some((entry) => entry.toLowerCase() === host.toLowerCase());
  }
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
  if (trimmed.length === 0) {
    return;
  }
  if (!urls.includes(trimmed)) {
    urls.push(trimmed);
  }
}

/**
 * Takes the host of a URL or a bare host with a path, lower-cased.
 *
 * @param {string} url The URL.
 * @returns {string} The host without user information or port.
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
 * Tells whether a URL starts with the https scheme.
 *
 * @param {string} url The URL.
 * @returns {boolean} True when the trimmed URL starts with https://.
 */
function isHttps(url) {
  return url.trim().toLowerCase().startsWith("https://");
}

/**
 * Tells whether a URL names a plaintext HTTP endpoint.
 *
 * @param {string} url The URL.
 * @returns {boolean} True when the URL parses and its scheme is http.
 */
function isHttp(url) {
  const trimmed = url.trim();
  if (!URL.canParse(trimmed)) {
    return false;
  }
  return new URL(trimmed).protocol === "http:";
}

/**
 * Adds one finding for a rule.
 *
 * @param {DeliverabilityReport} report The report the finding goes into.
 * @param {object} rule The rule that fired; its severity and source decide the finding's.
 * @param {string} message The explanation.
 * @param {string} evidence The offending text; never blank.
 * @returns {void}
 */
function add(report, rule, message, evidence) {
  report.add(new DeliverabilityFinding(rule.code, rule.severity, message, evidence, rule.source));
}

/**
 * Names one sample message with its index.
 *
 * @param {number} index The zero-based sample index.
 * @param {string|null} sample The sample text.
 * @returns {string} `sample[i]: text`.
 */
function sampleEvidence(index, sample) {
  let text = typeof sample === "string" ? sample.trim() : "";
  if (text.length === 0) {
    text = "(empty sample)";
  }
  return `sample[${index}]: ${text}`;
}

/**
 * Names every sample message with its index.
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
 * Names a keyword list.
 *
 * @param {string[]} keywords The keywords.
 * @returns {string} The keywords joined by `, `, or a note when there are none.
 */
function joinKeywords(keywords) {
  const parts = keywords.map((keyword) => (typeof keyword === "string" ? keyword.trim() : "")).filter((keyword) => keyword.length > 0);
  if (parts.length === 0) {
    return "(no keywords)";
  }
  return parts.join(", ");
}

/**
 * Renders a brand name for a message.
 *
 * @param {string|null} brand The brand legal name.
 * @returns {string} The trimmed brand name, or a note.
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
 * @param {string|null} text The text.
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
 * @param {string} keyword The keyword to look for.
 * @returns {boolean} True when one entry equals the keyword.
 */
function hasKeyword(keywords, keyword) {
  return keywords.some((entry) => typeof entry === "string" && entry.trim().toLowerCase() === keyword.toLowerCase());
}

/**
 * Reports one policy URL that is supplied but does not use https.
 *
 * @param {DeliverabilityReport} report The report.
 * @param {object} rule The rule.
 * @param {string|null} url The URL.
 * @param {string} label What the URL is for.
 * @returns {void}
 */
function checkPolicyUrl(report, rule, url, label) {
  if (typeof url !== "string" || url.trim() === "" || isHttps(url)) {
    return;
  }
  add(report, rule, `The ${label} URL ${url.trim()} does not use https.`, url.trim());
}

const EVALUATORS = Object.freeze({
  "campaign.use-case-missing": (preflight, rule, registration, report) => {
    if (registration.useCase !== CampaignUseCase.None) {
      return;
    }
    add(
      report,
      rule,
      "The registration declares no campaign use case, and The Campaign Registry rejects a campaign that does not name one.",
      "use case: None",
    );
  },

  "campaign.description-vague": (preflight, rule, registration, report) => {
    const description = typeof registration.description === "string" ? registration.description.trim() : "";
    const evidence = description.length === 0 ? "(no description)" : description;
    if (description.length < preflight.parameters.minDescriptionLength) {
      add(
        report,
        rule,
        `The campaign description is shorter than ${preflight.parameters.minDescriptionLength} characters, which a reviewer treats as vague.`,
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
  },

  "campaign.samples-too-few": (preflight, rule, registration, report) => {
    const count = registration.sampleMessages.length;
    if (count >= preflight.parameters.minSamples) {
      return;
    }
    add(
      report,
      rule,
      `The registration supplies ${count} sample messages and a registry asks for at least ${preflight.parameters.minSamples}.`,
      `sample messages: ${count}`,
    );
  },

  "campaign.samples-too-many": (preflight, rule, registration, report) => {
    const count = registration.sampleMessages.length;
    if (count <= preflight.parameters.maxSamples) {
      return;
    }
    add(
      report,
      rule,
      `The registration supplies ${count} sample messages and a registry asks for no more than ${preflight.parameters.maxSamples}.`,
      `sample messages: ${count}`,
    );
  },

  "campaign.sample-missing-brand": (preflight, rule, registration, report) => {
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
  },

  "campaign.sample-missing-opt-out": (preflight, rule, registration, report) => {
    for (const sample of registration.sampleMessages) {
      if (typeof sample === "string" && preflight.optOut.test(sample)) {
        return;
      }
    }
    add(
      report,
      rule,
      "No sample message tells the recipient how to opt out, and carriers require opt-out wording in every sample.",
      joinSamples(registration.sampleMessages),
    );
  },

  "campaign.public-shortener": (preflight, rule, registration, report) => {
    registration.sampleMessages.forEach((sample, index) => {
      const reported = new Set();
      for (const url of preflight.urlsIn(sample)) {
        const host = hostOf(url);
        if (host.length === 0 || !preflight.isShortener(host) || reported.has(host)) {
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
  },

  "campaign.sample-use-case-mismatch": (preflight, rule, registration, report) => {
    const useCase = registration.useCase;
    if (
      useCase === CampaignUseCase.Marketing
      || useCase === CampaignUseCase.Mixed
      || useCase === CampaignUseCase.LowVolumeMixed
    ) {
      return;
    }

    registration.sampleMessages.forEach((sample, index) => {
      const keyword = preflight.marketingKeywordIn(sample);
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
  },

  "campaign.links-undeclared": (preflight, rule, registration, report) => {
    if (registration.messagesContainLinks === true) {
      return;
    }
    registration.sampleMessages.forEach((sample, index) => {
      const urls = preflight.urlsIn(sample);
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
  },

  "campaign.links-not-in-samples": (preflight, rule, registration, report) => {
    if (registration.messagesContainLinks !== true) {
      return;
    }
    for (const sample of registration.sampleMessages) {
      if (preflight.urlsIn(sample).length > 0) {
        return;
      }
    }
    add(
      report,
      rule,
      "The registration says its messages contain links, and no sample message has a URL.",
      joinSamples(registration.sampleMessages),
    );
  },

  "campaign.opt-in-unproven": (preflight, rule, registration, report) => {
    const method = registration.optInMethod;
    if (method === OptInMethod.None) {
      add(
        report,
        rule,
        "The registration names no opt-in method, and a carrier needs a stored record that the recipient agreed.",
        "opt-in method: None",
      );
      return;
    }
    if (method !== OptInMethod.Verbal && method !== OptInMethod.Other) {
      return;
    }
    if (typeof registration.optInEvidence === "string" && registration.optInEvidence.trim() !== "") {
      return;
    }
    add(
      report,
      rule,
      `The registration describes opt-in as ${method} and supplies no written evidence, which a carrier cannot audit.`,
      `opt-in method: ${method}`,
    );
  },

  "campaign.opt-out-keywords": (preflight, rule, registration, report) => {
    if (hasKeyword(registration.optOutKeywords, "STOP")) {
      return;
    }
    add(
      report,
      rule,
      "The opt-out keywords do not include STOP, and carriers require STOP for every campaign.",
      joinKeywords(registration.optOutKeywords),
    );
  },

  "campaign.help-missing": (preflight, rule, registration, report) => {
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
  },

  "campaign.frequency-missing": (preflight, rule, registration, report) => {
    if (typeof registration.messageFrequency === "string" && registration.messageFrequency.trim() !== "") {
      return;
    }
    add(
      report,
      rule,
      "The registration does not state the message frequency, and carriers reject a campaign without it.",
      "(no message frequency)",
    );
  },

  "campaign.privacy-missing": (preflight, rule, registration, report) => {
    if (typeof registration.privacyPolicyUrl === "string" && registration.privacyPolicyUrl.trim() !== "") {
      return;
    }
    add(
      report,
      rule,
      "The registration has no privacy policy URL, and a registry rejects a campaign without one.",
      "(no privacy policy URL)",
    );
  },

  "campaign.url-not-https": (preflight, rule, registration, report) => {
    checkPolicyUrl(report, rule, registration.privacyPolicyUrl, "privacy policy");
    checkPolicyUrl(report, rule, registration.termsUrl, "terms");

    for (const evidenceUrl of preflight.urlsIn(registration.optInEvidence)) {
      if (!isHttp(evidenceUrl)) {
        continue;
      }
      add(
        report,
        rule,
        `The opt-in evidence links to ${evidenceUrl}, which does not use https.`,
        evidenceUrl,
      );
    }
  },

  "campaign.privacy-no-sms-statement": (preflight, rule, registration, report) => {
    if (typeof registration.privacyPolicyText !== "string" || registration.privacyPolicyText.trim() === "") {
      return;
    }
    const text = registration.privacyPolicyText.trim();
    if (preflight.privacyStatement.test(text) || preflight.privacyStatementSwapped.test(text)) {
      return;
    }
    add(
      report,
      rule,
      "The privacy policy text does not state that mobile information is not shared with third parties for marketing, which a carrier asks for.",
      text,
    );
  },

  "campaign.privacy-text-not-supplied": (preflight, rule, registration, report) => {
    if (typeof registration.privacyPolicyText === "string" && registration.privacyPolicyText.trim() !== "") {
      return;
    }
    add(
      report,
      rule,
      "The caller supplied no privacy policy text, so the SMS data-sharing statement was not checked.",
      "(no privacy policy text)",
    );
  },

  "campaign.terms-missing": (preflight, rule, registration, report) => {
    if (typeof registration.termsUrl === "string" && registration.termsUrl.trim() !== "") {
      return;
    }
    add(
      report,
      rule,
      "The registration has no terms of service URL, which a registry asks for next to the privacy policy.",
      "(no terms URL)",
    );
  },

  "campaign.charity-needs-ein": (preflight, rule, registration, report) => {
    const hasEin = typeof registration.ein === "string" && registration.ein.trim() !== "";
    if (registration.useCase !== CampaignUseCase.Charity || hasEin) {
      return;
    }
    add(
      report,
      rule,
      "The registration declares the Charity use case and supplies no EIN, which a registry asks for to confirm the nonprofit.",
      "use case: Charity, EIN: (none)",
    );
  },

  "campaign.prohibited-content": (preflight, rule, registration, report) => {
    if (registration.prohibitedContent !== true) {
      return;
    }
    add(
      report,
      rule,
      "The registration flags prohibited content: sex, hate, alcohol, firearms or tobacco, which carriers do not allow in A2P messages.",
      "prohibited content flag: true",
    );
  },

  "campaign.age-gated": (preflight, rule, registration, report) => {
    if (registration.ageGatedContent !== true) {
      return;
    }
    add(
      report,
      rule,
      "The registration flags age-gated content, which a carrier reviews by hand and may refuse for an A2P campaign.",
      "age-gated content flag: true",
    );
  },
});
