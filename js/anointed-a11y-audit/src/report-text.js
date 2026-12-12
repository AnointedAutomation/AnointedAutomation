// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The plain-text report for the people who own the content: what a visitor cannot do, how many problems there are, what
 * to fix first and where each one sits. The text matches the .NET `A11yReportWriter.ToText`, so a pipeline can compare the
 * two stacks byte for byte.
 */

import { LIMITATION, TOP_RULE_COUNT, impactName, ruleGroups, summary } from "./report-common.js";

/**
 * The plain-text report.
 * @param {object} site The site result.
 * @returns {string} The report text, ending with a newline.
 */
export function toText(site) {
  const lines = [`Accessibility report for ${site.siteUrl}`, "", summary(site), ""];

  const groups = ruleGroups(site);
  if (groups.length > 0) {
    lines.push("What to fix first:");
    groups.slice(0, TOP_RULE_COUNT).forEach((group, index) => {
      lines.push(`  ${index + 1}. ${group.ruleId} (${group.count} ${group.count === 1 ? "place" : "places"}): ${group.help}`);
      lines.push(`     ${group.helpUrl}`);
    });
    lines.push("");
  }

  for (const page of site.pages) {
    lines.push(`Page ${page.url}`);
    if (page.failure !== null) {
      lines.push(`  Could not be read: ${page.failure}`, "");
      continue;
    }
    if (page.findings.length === 0) {
      lines.push("  No problem found by the checks that can run without a browser.", "");
      continue;
    }
    for (const finding of page.findings) {
      lines.push(`  line ${finding.line}, column ${finding.column} [${impactName(finding.impact)}] ${finding.ruleId}: ${finding.message} (${finding.path})`);
    }
    lines.push("");
  }

  if (site.siteFindings.length > 0) {
    lines.push("Problems on the site as a whole:");
    for (const finding of site.siteFindings) {
      lines.push(`  line ${finding.line}, column ${finding.column} [${impactName(finding.impact)}] ${finding.ruleId}: ${finding.message} (${finding.path})`);
    }
    lines.push("");
  }

  lines.push(LIMITATION);
  return `${lines.join("\n")}\n`;
}
