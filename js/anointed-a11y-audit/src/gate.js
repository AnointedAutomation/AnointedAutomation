// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The CI gate: a run passes when it read at least one page and its new failed findings are at most fail-under, and a
 * baseline file accepts the problems a team has agreed to fix later. A run that read no page fails, because a site the
 * audit could not reach is not a clean site. The decision counts match the .NET `A11yGate`.
 */

import { allFindings } from "./engine.js";
import { A11yStatus } from "./model.js";

export { BASELINE_VERSION, baselineFromFindings, baselineFromSite, parseBaseline } from "./baseline.js";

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
