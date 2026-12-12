// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The Markdown report: the counts table, the first fixes with their help pages, every page's problems and the note about
 * what a static check cannot see. The text matches the .NET `A11yReportWriter.ToMarkdown`, so a pipeline can compare the
 * two stacks byte for byte.
 */

import { LIMITATION, TOP_RULE_COUNT, impactName, ruleGroups, summary } from "./report-common.js";

/**
 * The Markdown report.
 * @param {object} site The site result.
 * @returns {string} The report text, ending with a newline.
 */
export function toMarkdown(site) {
  const lines = [`# Accessibility report for ${site.siteUrl}`, "", summary(site), ""];
  lines.push("| How much it blocks | Problems |", "|---|---:|");
  lines.push(`| Critical | ${site.failedByImpact.critical} |`);
  lines.push(`| Serious | ${site.failedByImpact.serious} |`);
  lines.push(`| Moderate | ${site.failedByImpact.moderate} |`);
  lines.push(`| Minor | ${site.failedByImpact.minor} |`, "");

  const groups = ruleGroups(site);
  if (groups.length > 0) {
    lines.push("## What to fix first", "");
    groups.slice(0, TOP_RULE_COUNT).forEach((group, index) => {
      lines.push(`${index + 1}. **${group.ruleId}** (${group.count} ${group.count === 1 ? "place" : "places"}): ${group.help.replaceAll("|", "\\|")} [How to fix](${group.helpUrl})`);
    });
    lines.push("");
  }

  for (const page of site.pages) {
    lines.push(`## ${page.url}`, "");
    if (page.failure !== null) {
      lines.push(`Could not be read: ${page.failure.replaceAll("|", "\\|")}`, "");
      continue;
    }
    if (page.findings.length === 0) {
      lines.push("No problem found by the checks that can run without a browser.", "");
      continue;
    }
    for (const finding of page.findings) {
      lines.push(`- **${impactName(finding.impact)}** \`${finding.ruleId}\` line ${finding.line}: ${finding.message.replaceAll("|", "\\|")} (\`${finding.path}\`)`);
    }
    lines.push("");
  }

  if (site.siteFindings.length > 0) {
    lines.push("## The site as a whole", "");
    for (const finding of site.siteFindings) {
      lines.push(`- **${impactName(finding.impact)}** \`${finding.ruleId}\`: ${finding.message.replaceAll("|", "\\|")}`);
    }
    lines.push("");
  }

  lines.push("---", "", LIMITATION);
  return `${lines.join("\n")}\n`;
}
