// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The rule and finding model of the kit. The numbers of the enums equal the .NET enums of AnointedAutomation.A11yAudit,
 * so both stacks name a finding the same way, and a report written by one stack reads the same as a report from the other.
 */

/** WCAG conformance level. None is the undetermined value and a rule never carries it. */
export const A11yLevel = Object.freeze({
  None: 0,
  A: 1,
  AA: 2,
});

/** How much a finding blocks a person, least to most severe. None is the undetermined value. */
export const A11yImpact = Object.freeze({
  None: 0,
  Minor: 1,
  Moderate: 2,
  Serious: 3,
  Critical: 4,
});

/** Whether a rule failed or needs a person to look. None is the undetermined value. */
export const A11yStatus = Object.freeze({
  None: 0,
  Failed: 1,
  NeedsReview: 2,
});

/** Where a finding came from. None is the undetermined value. */
export const A11ySource = Object.freeze({
  None: 0,
  Native: 1,
  Axe: 2,
  Both: 3,
});

const CRITERION = /^\d\.\d{1,2}\.\d{1,2}$/;
const HELP_URL_PREFIX = "https://www.w3.org/WAI/WCAG22/Understanding/";
const MAX_SNIPPET_LENGTH = 200;

/** The longest snippet kept, in characters, after escaping. */
export const MAX_SNIPPET = MAX_SNIPPET_LENGTH;

/** Asserts value is a non-empty string, throwing a clear TypeError otherwise. */
function requireNonEmptyString(value, message) {
  if (typeof value !== "string" || value.trim() === "") {
    throw new TypeError(message);
  }
}

/** Asserts level is A or AA. */
function requireLevel(level) {
  if (level !== A11yLevel.A && level !== A11yLevel.AA) {
    throw new TypeError("A rule needs a conformance level of A or AA.");
  }
}

/** Asserts impact is Minor, Moderate, Serious or Critical. */
function requireImpact(impact, message) {
  if (!Number.isInteger(impact) || impact < A11yImpact.Minor || impact > A11yImpact.Critical) {
    throw new TypeError(message);
  }
}

/** Asserts help URL points at a W3C Understanding page. */
function requireHelpUrl(helpUrl) {
  if (typeof helpUrl !== "string" || !helpUrl.startsWith(HELP_URL_PREFIX)) {
    throw new TypeError(`A rule help URL must start with ${HELP_URL_PREFIX}.`);
  }
}

/** Asserts every criterion matches major.minor.sub, for example 1.1.1. */
function requireCriteria(criteria) {
  if (!Array.isArray(criteria) || criteria.length === 0) {
    throw new TypeError("A rule needs at least one WCAG success criterion.");
  }
  for (const criterion of criteria) {
    if (typeof criterion !== "string" || !CRITERION.test(criterion)) {
      throw new TypeError(`The WCAG success criterion '${criterion}' is not major.minor.sub, for example 1.1.1.`);
    }
  }
}

/** Asserts status is Failed or NeedsReview. */
function requireStatus(status) {
  if (status !== A11yStatus.Failed && status !== A11yStatus.NeedsReview) {
    throw new TypeError("A finding needs a status of Failed or NeedsReview.");
  }
}

/** Asserts line is 1-based. */
function requireLine(line) {
  if (!Number.isInteger(line) || line < 1) {
    throw new TypeError("A finding line is 1-based.");
  }
}

/** Asserts column is 1-based. */
function requireColumn(column) {
  if (!Number.isInteger(column) || column < 1) {
    throw new TypeError("A finding column is 1-based.");
  }
}

/** Asserts source is Native, Axe or Both. */
function requireSource(source) {
  if (!Number.isInteger(source) || source < A11ySource.Native || source > A11ySource.Both) {
    throw new TypeError("A finding needs a source.");
  }
}

/**
 * Escapes HTML the way the .NET WebUtility.HtmlEncode does, so both stacks print the same snippet.
 * @param {string} value The text to escape.
 * @returns {string} The escaped text.
 */
export function escapeHtml(value) {
  return value
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll("\"", "&quot;")
    .replaceAll("'", "&#39;");
}

/** One accessibility rule and the WCAG 2.2 criteria it tests. */
export class A11yRule {
  /**
   * @param {string} id Stable kebab-case id, for example "img-alt".
   * @param {string[]} criteria The WCAG 2.2 success criteria, for example ["1.1.1"].
   * @param {number} level One of A11yLevel, A or AA.
   * @param {number} impact One of A11yImpact, not None.
   * @param {string} help Plain-language explanation and fix.
   * @param {string} helpUrl The W3C Understanding page, under https://www.w3.org/WAI/WCAG22/Understanding/.
   */
  constructor(id, criteria, level, impact, help, helpUrl) {
    requireNonEmptyString(id, "A rule needs an id.");
    requireCriteria(criteria);
    requireLevel(level);
    requireImpact(impact, "A rule needs an impact.");
    requireNonEmptyString(help, "A rule needs help text.");
    requireHelpUrl(helpUrl);
    this.id = id;
    this.criteria = [...criteria];
    this.level = level;
    this.impact = impact;
    this.help = help;
    this.helpUrl = helpUrl;
  }

  /** @returns {string} The rule as "id (criteria, level)". */
  toString() {
    return `${this.id} (${this.criteria.join(", ")}, ${this.level})`;
  }
}

/** One accessibility result on one page: the rule, the element and the plain-language message. */
export class A11yFinding {
  /**
   * @param {string} ruleId Stable kebab-case rule id.
   * @param {number} status One of A11yStatus, Failed or NeedsReview.
   * @param {number} impact One of A11yImpact, not None.
   * @param {string} pageUrl The absolute page URL.
   * @param {string} path The selector path of the element.
   * @param {string} snippet The element's HTML; escaped, then cut to 200 characters.
   * @param {string} message Plain-language explanation and fix.
   * @param {number} line The 1-based source line of the start tag.
   * @param {number} column The 1-based source column of the start tag.
   * @param {number} source One of A11ySource, not None.
   * @param {string|null} elementText The element's own visible text, or null when it has none.
   * @param {string|null} headingText The text of the nearest heading before the element, or null when there is none.
   */
  constructor(ruleId, status, impact, pageUrl, path, ...rest) {
    const [snippet, message, line, column, source, elementText, headingText] = rest;
    requireNonEmptyString(ruleId, "A finding needs a rule id.");
    requireStatus(status);
    requireImpact(impact, "A finding needs an impact.");
    requireNonEmptyString(pageUrl, "A finding needs a page URL.");
    requireNonEmptyString(path, "A finding needs a selector path.");
    requireNonEmptyString(snippet, "A finding needs a HTML snippet.");
    requireNonEmptyString(message, "A finding needs a message.");
    requireLine(line);
    requireColumn(column);
    requireSource(source);

    this.ruleId = ruleId;
    this.status = status;
    this.impact = impact;
    this.pageUrl = pageUrl;
    this.path = path;
    this.snippet = escapeHtml(snippet).slice(0, MAX_SNIPPET_LENGTH);
    this.message = message;
    this.line = line;
    this.column = column;
    this.source = source;
    this.elementText = typeof elementText === "string" && elementText.trim() !== "" ? elementText : null;
    this.headingText = typeof headingText === "string" && headingText.trim() !== "" ? headingText : null;
  }

  /**
   * Builds a finding from one options object with the same fields as the positional constructor.
   * @param {object} options The finding fields.
   * @returns {A11yFinding} The finding.
   */
  static fromOptions(options) {
    if (options === null || typeof options !== "object") {
      throw new TypeError("A finding needs an options object.");
    }
    const {
      ruleId,
      status,
      impact,
      pageUrl,
      path,
      snippet,
      message,
      line,
      column,
      source,
      elementText = null,
      headingText = null,
    } = options;
    return new A11yFinding(ruleId, status, impact, pageUrl, path, snippet, message, line, column, source, elementText, headingText);
  }

  /** @returns {string} The finding as "[impact] ruleId: message (path)". */
  toString() {
    return `[${this.impact}] ${this.ruleId}: ${this.message} (${this.path})`;
  }
}
