// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The CI gate: a run passes when it read at least one page and its new failed findings are at most fail-under, and a
 * baseline file accepts the problems a team has agreed to fix later. A run that read no page fails, because a site the
 * audit could not reach is not a clean site. The decision counts match the .NET `A11yGate`.
 */

import { allFindings } from "./engine.js";
import { A11yStatus } from "./model.js";

export { BASELINE_VERSION, baselineFromFindings, baselineFromSite, parseBaseline } from "./baseline.js";

function validateGateInput(site, failUnder) {
  if (!Number.isInteger(failUnder) || failUnder < 0) {
    throw new TypeError("fail-under cannot be negative.");
  }
  if (site === null || typeof site !== "object" || !Array.isArray(site.pages)) {
    throw new TypeError("The gate needs the site result with its pages.");
  }
}

function countReadPages(pages) {
  return pages.filter((page) => page.failure === null || page.failure === undefined).length;
}

function isBaselineAccepted(baseline, finding) {
  return baseline !== null && baseline !== undefined && baseline.contains(finding);
}

/**
 * Decides whether a run passes the gate.
 * @param {object} site The site result.
 * @param {number} failUnder The largest number of new failed findings that passes.
 * @param {{contains: (finding: import("./model.js").A11yFinding) => boolean}|null} baseline The accepted findings, or null.
 * @returns {{failed: number, newFailed: number, acceptedByBaseline: number, needsReview: number, failUnder: number, pagesRead: number, readNothing: boolean, passed: boolean}} The decision.
 */
export function evaluateGate(site, failUnder, baseline) {
  validateGateInput(site, failUnder);

  const pagesRead = countReadPages(site.pages);
  const findings = allFindings(site).reduce(
    (acc, finding) => {
      if (finding.status !== A11yStatus.Failed) {
        return acc;
      }
      acc.failed++;
      if (!isBaselineAccepted(baseline, finding)) {
        acc.newFailed++;
      } else {
        acc.acceptedByBaseline++;
      }
      return acc;
    },
    { failed: 0, newFailed: 0, acceptedByBaseline: 0 },
  );

  return {
    failed: findings.failed,
    newFailed: findings.newFailed,
    acceptedByBaseline: findings.acceptedByBaseline,
    needsReview: site.needsReviewCount,
    failUnder,
    pagesRead,
    readNothing: pagesRead === 0,
    passed: pagesRead > 0 && findings.newFailed <= failUnder,
  };
}
