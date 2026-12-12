// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The plain-language report for the people who own the content: what a visitor cannot do, how many problems there are,
 * what to fix first and where each one sits. The text, the Markdown, the HTML and the JSON shapes match the .NET
 * AnointedAutomation.A11yAudit report, so a pipeline can compare the two stacks.
 */

import { allFindings } from "./engine.js";
import { escapeHtml } from "./model.js";
import { ruleRegistry } from "./registry.js";

const TOP_RULE_COUNT = 5;
const QUICK_REFERENCE = "https://www.w3.org/WAI/WCAG22/quickref/";

const LIMITATION = "This tool reads the HTML of each page. It finds many WCAG 2.2 AA problems but not all of them: color "
  + "contrast, focus order, keyboard traps, target size and content on hover need a browser and a person. "
  + "Check the site by hand before you call it accessible.";

/** The one-sentence summary the formats share. */
function summary(site) {
  const pages = site.pagesAudited;
  const failed = Object.values(site.failedByImpact).reduce((total, count) => total + count, 0);
  const read = site.pagesFailed > 0 ? `, ${site.pagesFailed} could not be read` : "";
  return `${pages} ${pages === 1 ? "page" : "pages"} checked${read}. ${failed} ${failed === 1 ? "problem stops someone from using the site" : "problems stop people from using the site"}. ${site.needsReviewCount} ${site.needsReviewCount === 1 ? "more thing needs a person to look" : "more things need a person to look"}.`;
}

/** Groups the failed findings by rule, most places first, then by rule id. */
function ruleGroups(site) {
  const counts = new Map();
  for (const finding of allFindings(site)) {
    if (finding.status !== 1) {
      continue;
    }
    counts.set(finding.ruleId, (counts.get(finding.ruleId) ?? 0) + 1);
  }

  return [...counts.entries()]
    .map(([ruleId, count]) => {
      const rule = ruleRegistry.allRules().find((entry) => entry.id === ruleId) ?? null;
      return {
        ruleId,
        count,
        help: rule === null ? "See the help page for this rule." : rule.help,
        helpUrl: rule === null ? QUICK_REFERENCE : rule.helpUrl,
      };
    })
    .sort((left, right) => (right.count - left.count) || (left.ruleId < right.ruleId ? -1 : left.ruleId > right.ruleId ? 1 : 0));
}

/** The plain-text report. */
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

/** The Markdown report. */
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

/** The one-page HTML report, with no script and no external file. */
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

  const groups = ruleGroups(site);
  if (groups.length > 0) {
    lines.push("<h2>What to fix first</h2>", "<ol>");
    for (const group of groups.slice(0, TOP_RULE_COUNT)) {
      lines.push(`<li><code>${escapeHtml(group.ruleId)}</code> (${group.count} ${group.count === 1 ? "place" : "places"}): ${escapeHtml(group.help)} <a href="${escapeHtml(group.helpUrl)}">How to fix</a></li>`);
    }
    lines.push("</ol>");
  }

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

  if (site.siteFindings.length > 0) {
    lines.push("<h2>The site as a whole</h2>", "<ul>");
    for (const finding of site.siteFindings) {
      lines.push(`<li><span class="impact-${impactName(finding.impact)}">${impactName(finding.impact)}</span> <code>${escapeHtml(finding.ruleId)}</code>: ${escapeHtml(finding.message)}</li>`);
    }
    lines.push("</ul>");
  }

  lines.push(`<p class="limitation">${escapeHtml(LIMITATION)}</p>`, "</body>", "</html>");
  return `${lines.join("\n")}\n`;
}

/** The run as JSON, in the same shape the .NET report writes. */
export function toJson(site) {
  return `${JSON.stringify(jsonReport(site), null, 2)}\n`;
}

/**
 * The run as a plain object, so a caller can pass it on without parsing text.
 * @param {object} site The site result.
 * @returns {object} The JSON-ready report.
 */
export function jsonReport(site) {
  return {
    siteUrl: site.siteUrl,
    pagesAudited: site.pagesAudited,
    pagesFailed: site.pagesFailed,
    pagesSkippedByCap: site.pagesSkippedByCap,
    pagesSkippedByRobots: site.pagesSkippedByRobots,
    needsReviewCount: site.needsReviewCount,
    failedByImpact: site.failedByImpact,
    topRules: (site.topRules ?? []).map((rule) => ({ ruleId: rule.ruleId, count: rule.count })),
    worstPages: (site.worstPages ?? []).map((page) => ({ url: page.url, count: page.count })),
    pages: site.pages.map((page) => ({
      url: page.url,
      finalUrl: page.finalUrl,
      statusCode: page.statusCode,
      contentType: page.contentType,
      bytesRead: page.bytesRead,
      truncated: page.truncated,
      failure: page.failure,
      findings: page.findings.map(jsonFinding),
    })),
    siteFindings: site.siteFindings.map(jsonFinding),
  };
}

/** One finding as the JSON report writes it. */
function jsonFinding(finding) {
  return {
    ruleId: finding.ruleId,
    status: finding.status === 2 ? "needsReview" : "failed",
    impact: impactName(finding.impact),
    pageUrl: finding.pageUrl,
    path: finding.path,
    snippet: finding.snippet,
    message: finding.message,
    line: finding.line,
    column: finding.column,
    source: sourceName(finding.source),
  };
}

/** The lower-case impact name the JSON and the HTML use. */
function impactName(impact) {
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

/** The lower-case source name the JSON uses. */
function sourceName(source) {
  switch (source) {
    case 2:
      return "axe";
    case 3:
      return "both";
    default:
      return "native";
  }
}
