// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The engine: it parses a page, runs every page rule, runs the site rules over the whole site and keeps the findings in
 * document order then rule id, the same order the .NET engine uses. It reads no network, so the same bytes always give
 * the same findings.
 */

import { parseHtml } from "./html.js";
import { A11yImpact, A11yStatus } from "./model.js";
import { pageRules, siteRules } from "./rules.js";

/**
 * Orders findings by line, then column, then rule id, the one order both stacks use.
 * @param {import("./model.js").A11yFinding} left The first finding.
 * @param {import("./model.js").A11yFinding} right The second finding.
 * @returns {number} A negative number, zero or a positive number.
 */
export function compareFindings(left, right) {
  if (left.line !== right.line) {
    return left.line - right.line;
  }
  if (left.column !== right.column) {
    return left.column - right.column;
  }
  return left.ruleId < right.ruleId ? -1 : left.ruleId > right.ruleId ? 1 : 0;
}

/**
 * Evaluates every page rule on one page.
 * @param {string} html The page HTML.
 * @param {{pageUrl: string, truncated: boolean}} context The page URL and whether the body was cut.
 * @returns {import("./model.js").A11yFinding[]} The findings, in document order then rule id.
 */
export function evaluatePage(html, context) {
  if (typeof html !== "string") {
    throw new TypeError("An evaluation needs the page HTML.");
  }
  if (context === null || typeof context !== "object" || typeof context.pageUrl !== "string" || context.pageUrl === "") {
    throw new TypeError("An evaluation needs the page context.");
  }

  const document = parseHtml(html);
  const findings = [];
  for (const pageRule of pageRules) {
    const ruleFindings = pageRule.evaluate(document, context);
    if (!Array.isArray(ruleFindings)) {
      throw new TypeError(`The rule '${pageRule.rule.id}' returned no findings list.`);
    }
    findings.push(...ruleFindings);
  }
  return findings.sort(compareFindings);
}

/**
 * Evaluates every site rule over a whole site.
 * @param {{context: {pageUrl: string, truncated: boolean}, html: string}[]} pages Every audited page, in crawl order.
 * @returns {import("./model.js").A11yFinding[]} The findings, in document order then rule id.
 */
export function evaluateSite(pages) {
  if (!Array.isArray(pages)) {
    throw new TypeError("A site evaluation needs the pages.");
  }

  const parsed = pages.map((page) => {
    if (page === null || typeof page !== "object" || typeof page.html !== "string" || typeof page.context !== "object") {
      throw new TypeError("A page entry needs its HTML and its context.");
    }
    return { context: page.context, document: parseHtml(page.html) };
  });

  const findings = [];
  for (const siteRule of siteRules) {
    const ruleFindings = siteRule.evaluate(parsed);
    if (!Array.isArray(ruleFindings)) {
      throw new TypeError(`The rule '${siteRule.rule.id}' returned no findings list.`);
    }
    findings.push(...ruleFindings);
  }
  return findings.sort(compareFindings);
}

/**
 * Counts the failed findings per impact, in the order the report prints them.
 * @param {import("./model.js").A11yFinding[]} findings The findings to count.
 * @returns {{critical: number, serious: number, moderate: number, minor: number}} The counts.
 */
export function failedByImpact(findings) {
  const counts = { critical: 0, serious: 0, moderate: 0, minor: 0 };
  for (const finding of findings) {
    if (finding.status !== A11yStatus.Failed) {
      continue;
    }
    if (finding.impact === A11yImpact.Critical) {
      counts.critical++;
    } else if (finding.impact === A11yImpact.Serious) {
      counts.serious++;
    } else if (finding.impact === A11yImpact.Moderate) {
      counts.moderate++;
    } else if (finding.impact === A11yImpact.Minor) {
      counts.minor++;
    }
  }
  return counts;
}

/**
 * Audits a list of pages that are already in hand, which is the offline path: no fetch, no crawl, one report.
 * @param {string} siteUrl The URL the site is known by.
 * @param {{url: string, html: string, truncated?: boolean}[]} pages The pages to audit.
 * @returns {{siteUrl: string, pagesAudited: number, pagesFailed: number, pagesSkippedByCap: number, pagesSkippedByRobots: number, needsReviewCount: number, failedByImpact: {critical: number, serious: number, moderate: number, minor: number}, pages: {url: string, finalUrl: string, statusCode: number|null, contentType: string|null, bytesRead: number, truncated: boolean, failure: string|null, findings: import("./model.js").A11yFinding[]}[], siteFindings: import("./model.js").A11yFinding[]}} The site result, in the same shape the .NET report writes.
 */
export function auditPages(siteUrl, pages) {
  if (typeof siteUrl !== "string" || siteUrl.trim() === "") {
    throw new TypeError("An audit needs the site URL.");
  }
  if (!Array.isArray(pages)) {
    throw new TypeError("An audit needs the pages.");
  }

  const results = pages.map((page) => {
    const context = { pageUrl: page.url, truncated: page.truncated === true };
    return {
      url: page.url,
      finalUrl: page.url,
      statusCode: 200,
      contentType: "text/html",
      bytesRead: page.html.length,
      truncated: context.truncated,
      failure: null,
      findings: evaluatePage(page.html, context),
      context,
    };
  });

  const siteFindings = evaluateSite(pages.map((page, index) => ({ context: results[index].context, html: page.html })));
  const allFindings = [...results.flatMap((page) => page.findings), ...siteFindings];

  return {
    siteUrl,
    pagesAudited: results.length,
    pagesFailed: 0,
    pagesSkippedByCap: 0,
    pagesSkippedByRobots: 0,
    needsReviewCount: allFindings.filter((finding) => finding.status === A11yStatus.NeedsReview).length,
    failedByImpact: failedByImpact(allFindings),
    pages: results.map((page) => ({
      url: page.url,
      finalUrl: page.finalUrl,
      statusCode: page.statusCode,
      contentType: page.contentType,
      bytesRead: page.bytesRead,
      truncated: page.truncated,
      failure: page.failure,
      findings: page.findings,
    })),
    siteFindings,
    findings: allFindings,
  };
}

/**
 * Every finding of a site result: the page findings in page order, then the site findings.
 * @param {{pages: {findings: import("./model.js").A11yFinding[]}[], siteFindings: import("./model.js").A11yFinding[]}} site The site result.
 * @returns {import("./model.js").A11yFinding[]} The findings.
 */
export function allFindings(site) {
  return [...site.pages.flatMap((page) => page.findings), ...site.siteFindings];
}
