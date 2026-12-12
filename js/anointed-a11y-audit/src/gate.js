// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The CI gate and its baseline: a run passes when it read at least one page and its new failed findings are at most
 * fail-under, and a baseline file accepts the problems a team has agreed to fix later. A run that read no page fails,
 * because a site the audit could not reach is not a clean site. The JSON of the baseline matches the .NET baseline, so
 * one file serves both stacks.
 */

import { allFindings } from "./engine.js";
import { logWarning } from "./log.js";
import { A11yStatus } from "./model.js";

/** The only baseline format this version reads. */
export const BASELINE_VERSION = 1;

/** The key of one accepted finding. */
function key(ruleId, pageUrl, path) {
  return `${ruleId}|${pageUrl}|${path}`;
}

/**
 * Reads a baseline file.
 * @param {string} json The file text.
 * @returns {{count: number, keys: Set<string>, contains: (finding: import("./model.js").A11yFinding) => boolean}} The baseline.
 */
export function parseBaseline(json) {
  if (typeof json !== "string" || json.trim() === "") {
    throw new TypeError("A baseline needs its JSON text.");
  }

  let data;
  try {
    data = JSON.parse(json);
  } catch (error) {
    logWarning("gate.parseBaseline", "The baseline text is not valid JSON, so the baseline cannot load.", error);
    throw new TypeError(`The baseline is not valid JSON: ${error.message}`);
  }
  if (data === null || typeof data !== "object" || data.version !== BASELINE_VERSION) {
    throw new TypeError(`A baseline must carry "version": ${BASELINE_VERSION}.`);
  }
  if (!Array.isArray(data.findings)) {
    throw new TypeError("A baseline must carry a findings array.");
  }

  const keys = new Set();
  for (const entry of data.findings) {
    for (const name of ["ruleId", "pageUrl", "path"]) {
      if (typeof entry[name] !== "string" || entry[name].trim() === "") {
        throw new TypeError(`A baseline finding needs a ${name}.`);
      }
    }
    keys.add(key(entry.ruleId, entry.pageUrl, entry.path));
  }

  return {
    count: keys.size,
    keys,
    contains: (finding) => keys.has(key(finding.ruleId, finding.pageUrl, finding.path)),
  };
}

/**
 * Builds a baseline from a run's findings.
 * @param {import("./model.js").A11yFinding[]} findings The accepted findings.
 * @param {string} siteUrl The site the findings belong to.
 * @returns {{count: number, keys: Set<string>, contains: (finding: import("./model.js").A11yFinding) => boolean, toJson: () => string}} The baseline.
 */
export function baselineFromFindings(findings, siteUrl) {
  if (!Array.isArray(findings)) {
    throw new TypeError("A baseline needs the findings.");
  }
  const keys = new Set(findings.map((finding) => key(finding.ruleId, finding.pageUrl ?? siteUrl, finding.path)));
  return {
    count: keys.size,
    keys,
    contains: (finding) => keys.has(key(finding.ruleId, finding.pageUrl, finding.path)),
    toJson: () => baselineJson(keys),
  };
}

/** Writes the baseline as JSON in a stable order. */
function baselineJson(keys) {
  const entries = [...keys].sort().map((entry) => {
    const first = entry.indexOf("|");
    const last = entry.lastIndexOf("|");
    return {
      ruleId: entry.slice(0, first),
      pageUrl: entry.slice(first + 1, last),
      path: entry.slice(last + 1),
    };
  });
  return `${JSON.stringify({ version: BASELINE_VERSION, findings: entries }, null, 2)}\n`;
}

/** Writes a baseline from a site result, ready for a file. */
export function baselineFromSite(site) {
  return baselineFromFindings(allFindings(site).filter((finding) => finding.status === A11yStatus.Failed), site.siteUrl);
}

/**
 * Decides whether a run passes the gate.
 * @param {object} site The site result.
 * @param {number} failUnder The largest number of new failed findings that passes.
 * @param {{contains: (finding: import("./model.js").A11yFinding) => boolean}|null} baseline The accepted findings, or null.
 * @returns {{failed: number, newFailed: number, acceptedByBaseline: number, needsReview: number, failUnder: number, pagesRead: number, readNothing: boolean, passed: boolean}} The decision.
 */
export function evaluateGate(site, failUnder, baseline) {
  if (!Number.isInteger(failUnder) || failUnder < 0) {
    throw new TypeError("fail-under cannot be negative.");
  }
  if (site === null || typeof site !== "object" || !Array.isArray(site.pages)) {
    throw new TypeError("The gate needs the site result with its pages.");
  }

  const pagesRead = site.pages.filter((page) => page.failure === null || page.failure === undefined).length;

  let failed = 0;
  let newFailed = 0;
  let acceptedByBaseline = 0;
  for (const finding of allFindings(site)) {
    if (finding.status !== A11yStatus.Failed) {
      continue;
    }
    failed++;
    if (baseline !== null && baseline !== undefined && baseline.contains(finding)) {
      acceptedByBaseline++;
      continue;
    }
    newFailed++;
  }

  return {
    failed,
    newFailed,
    acceptedByBaseline,
    needsReview: site.needsReviewCount,
    failUnder,
    pagesRead,
    readNothing: pagesRead === 0,
    passed: pagesRead > 0 && newFailed <= failUnder,
  };
}
