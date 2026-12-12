// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The parts the three report renderers share: the one-sentence summary, the rule groups of the failed findings, the
 * lower-case impact name and the note about what a static check cannot see. The text, the Markdown and the HTML renderer
 * each read these, so the three formats of one run always agree and match the .NET report byte for byte.
 */

import { allFindings } from "./engine.js";
import { ruleRegistry } from "./registry.js";

/** How many rule groups the report lists as the first fixes. */
export const TOP_RULE_COUNT = 5;

/** The page a rule without its own help page points at. */
export const QUICK_REFERENCE = "https://www.w3.org/WAI/WCAG22/quickref/";

/** The note every format ends with, so a reader never takes the run for a full audit. */
export const LIMITATION = "This tool reads the HTML of each page. It finds many WCAG 2.2 AA problems but not all of them: color "
  + "contrast, focus order, keyboard traps, target size and content on hover need a browser and a person. "
  + "Check the site by hand before you call it accessible.";

/**
 * The one-sentence summary the formats share.
 * @param {object} site The site result.
 * @returns {string} The sentence.
 */
export function summary(site) {
  const pages = site.pagesAudited;
  const failed = Object.values(site.failedByImpact).reduce((total, count) => total + count, 0);
  const read = site.pagesFailed > 0 ? `, ${site.pagesFailed} could not be read` : "";
  return `${pages} ${pages === 1 ? "page" : "pages"} checked${read}. ${failed} ${failed === 1 ? "problem stops someone from using the site" : "problems stop people from using the site"}. ${site.needsReviewCount} ${site.needsReviewCount === 1 ? "more thing needs a person to look" : "more things need a person to look"}.`;
}

/**
 * Groups the failed findings by rule, most places first, then by rule id.
 * @param {object} site The site result.
 * @returns {{ruleId: string, count: number, help: string, helpUrl: string}[]} The groups, in report order.
 */
export function ruleGroups(site) {
  const counts = new Map();
  for (const finding of allFindings(site)) {
    if (finding.status !== 1) {
      continue;
    }
    const seen = counts.get(finding.ruleId);
    counts.set(finding.ruleId, seen === undefined ? 1 : seen + 1);
  }

  return [...counts.entries()]
    .map(([ruleId, count]) => {
      const found = ruleRegistry.allRules().find((entry) => entry.id === ruleId);
      const rule = found === undefined ? null : found;
      return {
        ruleId,
        count,
        help: rule === null ? "See the help page for this rule." : rule.help,
        helpUrl: rule === null ? QUICK_REFERENCE : rule.helpUrl,
      };
    })
    .sort((left, right) => (right.count - left.count) || (left.ruleId < right.ruleId ? -1 : left.ruleId > right.ruleId ? 1 : 0));
}

/**
 * The lower-case impact name the JSON, the text, the Markdown and the HTML use.
 * @param {number} impact The impact value.
 * @returns {string} The name.
 */
export function impactName(impact) {
  switch (impact) {
    case 4:
      return "critical";
    case 3:
      return "serious";
    case 2:
      return "moderate";
    default:
      return "minor";
  }
}
