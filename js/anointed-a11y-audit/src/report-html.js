// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The one-page HTML report, with no script and no external file, so a team can open it from disk. The text matches the
 * .NET `A11yReportWriter.ToHtml`, so a pipeline can compare the two stacks byte for byte.
 */

import { escapeHtml } from "./model.js";
import { LIMITATION, TOP_RULE_COUNT, impactName, ruleGroups, summary } from "./report-common.js";

/** Writes the top fixes section of the HTML report, or nothing when there are none. */
function addTopFixes(lines, site) {
  const groups = ruleGroups(site);
  if (groups.length === 0) {
    return;
  }
  lines.push("<h2>What to fix first</h2>", "<ol>");
  for (const group of groups.slice(0, TOP_RULE_COUNT)) {
    lines.push(`<li><code>${escapeHtml(group.ruleId)}</code> (${group.count} ${group.count === 1 ? "place" : "places"}): ${escapeHtml(group.help)} <a href="${escapeHtml(group.helpUrl)}">How to fix</a></li>`);
  }
  lines.push("</ol>");
}

/** Writes every page section of the HTML report, including failed and clean pages. */
function addPages(lines, site) {
  for (const page of site.pages) {
    lines.push(`<h2>${escapeHtml(page.url)}</h2>`);
    if (page.failure !== null) {
      lines.push(`<p>Could not be read: ${escapeHtml(page.failure)}</p>`);
      continue;
    }
    if (page.findings.length === 0) {
      lines.push("<p>No problem found by the checks that can run without a browser.</p>");
      continue;
    }
    lines.push("<ul>");
    for (const finding of page.findings) {
      lines.push(`<li><span class="impact-${impactName(finding.impact)}">${impactName(finding.impact)}</span> <code>${escapeHtml(finding.ruleId)}</code> line ${finding.line}: ${escapeHtml(finding.message)} <code>${escapeHtml(finding.path)}</code> <code>${finding.snippet}</code></li>`);
    }
    lines.push("</ul>");
  }
}

/** Writes the site-wide findings section of the HTML report, or nothing when there are none. */
function addSiteFindings(lines, site) {
  if (site.siteFindings.length === 0) {
    return;
  }
  lines.push("<h2>The site as a whole</h2>", "<ul>");
  for (const finding of site.siteFindings) {
    lines.push(`<li><span class="impact-${impactName(finding.impact)}">${impactName(finding.impact)}</span> <code>${escapeHtml(finding.ruleId)}</code>: ${escapeHtml(finding.message)}</li>`);
  }
  lines.push("</ul>");
}

/**
 * The one-page HTML report.
 * @param {object} site The site result.
 * @returns {string} The report text, ending with a newline.
 */
export function toHtml(site) {
  const lines = [
    "<!DOCTYPE html>",
    "<html lang=\"en\">",
    "<head>",
    "<meta charset=\"utf-8\">",
    "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">",
    `<title>Accessibility report for ${escapeHtml(site.siteUrl)}</title>`,
    "<style>body{font-family:system-ui,sans-serif;line-height:1.5;margin:2rem auto;max-width:60rem;padding:0 1rem;color:#111}"
      + "h1,h2{line-height:1.2}table{border-collapse:collapse}th,td{border:1px solid #999;padding:.3rem .6rem;text-align:left}"
      + "code{background:#f2f2f2;padding:0 .2rem}.impact-critical{color:#8b0000;font-weight:bold}.impact-serious{color:#a33}"
      + ".impact-moderate{color:#664d00}.impact-minor{color:#444}.limitation{border-top:1px solid #999;margin-top:2rem;padding-top:1rem}</style>",
    "</head>",
    "<body>",
    `<h1>Accessibility report for ${escapeHtml(site.siteUrl)}</h1>`,
    `<p>${escapeHtml(summary(site))}</p>`,
    "<table>",
    "<caption>Problems by how much they block a visitor</caption>",
    "<tr><th scope=\"col\">How much it blocks</th><th scope=\"col\">Problems</th></tr>",
    `<tr><td>Critical</td><td>${site.failedByImpact.critical}</td></tr>`,
    `<tr><td>Serious</td><td>${site.failedByImpact.serious}</td></tr>`,
    `<tr><td>Moderate</td><td>${site.failedByImpact.moderate}</td></tr>`,
    `<tr><td>Minor</td><td>${site.failedByImpact.minor}</td></tr>`,
    "</table>",
  ];

  addTopFixes(lines, site);
  addPages(lines, site);
  addSiteFindings(lines, site);

  lines.push(`<p class="limitation">${escapeHtml(LIMITATION)}</p>`, "</body>", "</html>");
  return `${lines.join("\n")}\n`;
}
