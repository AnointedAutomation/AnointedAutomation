// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The rule and finding model, the rule registry and the HTML parser of the kit. The numbers of the enums equal the
 * .NET enums of AnointedAutomation.A11yAudit, so both stacks name a finding the same way.
 */

export { HtmlDocument, HtmlElement, parseHtml } from "./html.js";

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

/** Escapes HTML the way the .NET WebUtility.HtmlEncode does, so both stacks print the same snippet. */
function escapeHtml(value) {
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
    if (typeof id !== "string" || id.trim() === "") {
      throw new TypeError("A rule needs an id.");
    }
    if (!Array.isArray(criteria) || criteria.length === 0) {
      throw new TypeError("A rule needs at least one WCAG success criterion.");
    }
    if (level !== A11yLevel.A && level !== A11yLevel.AA) {
      throw new TypeError("A rule needs a conformance level of A or AA.");
    }
    if (!Number.isInteger(impact) || impact < A11yImpact.Minor || impact > A11yImpact.Critical) {
      throw new TypeError("A rule needs an impact.");
    }
    if (typeof help !== "string" || help.trim() === "") {
      throw new TypeError("A rule needs help text.");
    }
    if (typeof helpUrl !== "string" || !helpUrl.startsWith(HELP_URL_PREFIX)) {
      throw new TypeError(`A rule help URL must start with ${HELP_URL_PREFIX}.`);
    }
    for (const criterion of criteria) {
      if (typeof criterion !== "string" || !CRITERION.test(criterion)) {
        throw new TypeError(`The WCAG success criterion '${criterion}' is not major.minor.sub, for example 1.1.1.`);
      }
    }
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
   */
  constructor(ruleId, status, impact, pageUrl, path, snippet, message, line, column, source) {
    if (typeof ruleId !== "string" || ruleId.trim() === "") {
      throw new TypeError("A finding needs a rule id.");
    }
    if (status !== A11yStatus.Failed && status !== A11yStatus.NeedsReview) {
      throw new TypeError("A finding needs a status of Failed or NeedsReview.");
    }
    if (!Number.isInteger(impact) || impact < A11yImpact.Minor || impact > A11yImpact.Critical) {
      throw new TypeError("A finding needs an impact.");
    }
    for (const [value, label] of [[pageUrl, "page URL"], [path, "selector path"], [snippet, "HTML snippet"], [message, "message"]]) {
      if (typeof value !== "string" || value.trim() === "") {
        throw new TypeError(`A finding needs a ${label}.`);
      }
    }
    if (!Number.isInteger(line) || line < 1) {
      throw new TypeError("A finding line is 1-based.");
    }
    if (!Number.isInteger(column) || column < 1) {
      throw new TypeError("A finding column is 1-based.");
    }
    if (!Number.isInteger(source) || source < A11ySource.Native || source > A11ySource.Both) {
      throw new TypeError("A finding needs a source.");
    }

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
  }

  /** @returns {string} The finding as "[impact] ruleId: message (path)". */
  toString() {
    return `[${this.impact}] ${this.ruleId}: ${this.message} (${this.path})`;
  }
}

const pageRules = Object.freeze([]);
const siteRules = Object.freeze([]);

/** The one list of every rule the kit runs. Empty until the rule issues (#852 and #853) add entries. */
export const ruleRegistry = Object.freeze({
  pageRules,
  siteRules,

  /**
   * Finds a rule by id, page rules first, then site rules.
   * @param {string} id The stable kebab-case id.
   * @returns {A11yRule} The rule.
   */
  find(id) {
    if (typeof id !== "string" || id.trim() === "") {
      throw new TypeError("A rule lookup needs an id.");
    }
    for (const rule of [...pageRules, ...siteRules]) {
      if (rule.id === id) {
        return rule;
      }
    }
    const error = new Error(`No accessibility rule has the id '${id}'.`);
    error.name = "KeyNotFoundError";
    throw error;
  },

  /**
   * Every rule, page rules first, then site rules, sorted by id.
   * @returns {A11yRule[]} The rules.
   */
  allRules() {
    return [...pageRules, ...siteRules].sort((left, right) => (left.id < right.id ? -1 : left.id > right.id ? 1 : 0));
  },
});
