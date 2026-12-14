// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The JSON report of a run, in the same shape and property order the .NET `A11yJsonReport` writes, and the re-exports of
 * the three renderers that split out for #917: the text, the Markdown and the HTML.
 */

import { impactName } from "./report-common.js";

export { toText } from "./report-text.js";
export { toMarkdown } from "./report-md.js";
export { toHtml } from "./report-html.js";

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
