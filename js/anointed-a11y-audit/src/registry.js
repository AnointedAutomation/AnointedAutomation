// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The one list of every rule the kit runs, so the engine, the report and the CI gate read the same rules in the same
 * order. It mirrors RuleRegistry in AnointedAutomation.A11yAudit.
 */

import { pageRules, siteRules } from "./rules.js";

/** The one list of every rule the kit runs. */
export const ruleRegistry = Object.freeze({
  pageRules,
  siteRules,

  /**
   * Finds a rule by id, page rules first, then site rules.
   * @param {string} id The stable kebab-case id.
   * @returns {import("./model.js").A11yRule} The rule.
   */
  find(id) {
    if (typeof id !== "string" || id.trim() === "") {
      throw new TypeError("A rule lookup needs an id.");
    }
    for (const entry of [...pageRules, ...siteRules]) {
      if (entry.rule.id === id) {
        return entry.rule;
      }
    }
    const error = new Error(`No accessibility rule has the id '${id}'.`);
    error.name = "KeyNotFoundError";
    throw error;
  },

  /**
   * Every rule, page rules first, then site rules, sorted by id.
   * @returns {import("./model.js").A11yRule[]} The rules.
   */
  allRules() {
    return [...pageRules, ...siteRules]
      .map((entry) => entry.rule)
      .sort((left, right) => (left.id < right.id ? -1 : left.id > right.id ? 1 : 0));
  },
});
