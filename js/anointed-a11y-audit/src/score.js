// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The score of a run and the fingerprint of one finding, both deterministic, so two runs of one site give the same number
 * and the same fingerprint. This is the score of #856: 100 minus the weighted failed findings of a page, floored at 0, per
 * page and for the site (the mean of its page scores, rounded). The weights are documented here and never change without a
 * version bump.
 *
 * The report formats do not carry the score, so the byte parity with the .NET report is unchanged; the .NET score arrives
 * with #856.
 */

import { A11yImpact, A11yStatus } from "./model.js";
import { createHash } from "node:crypto";

/** The weight one failed finding of each impact subtracts from a page's 100. */
export const SCORE_WEIGHTS = Object.freeze({
  critical: 10,
  serious: 5,
  moderate: 2,
  minor: 1,
});

/**
 * The weight of one impact value.
 * @param {number} impact The impact.
 * @returns {number} The weight; an unknown impact weighs as minor.
 */
export function impactWeight(impact) {
  switch (impact) {
    case A11yImpact.Critical:
      return SCORE_WEIGHTS.critical;
    case A11yImpact.Serious:
      return SCORE_WEIGHTS.serious;
    case A11yImpact.Moderate:
      return SCORE_WEIGHTS.moderate;
    default:
      return SCORE_WEIGHTS.minor;
  }
}

/**
 * The score of one page: 100 minus the weight of its failed findings, and never below 0. A finding that needs review does
 * not lower the score, because no rule has decided it is a failure.
 * @param {object} page The page result.
 * @returns {number} The score, 0 to 100.
 */
export function pageScore(page) {
  if (page === null || typeof page !== "object" || !Array.isArray(page.findings)) {
    throw new TypeError("A page score needs the page result with its findings.");
  }

  let lost = 0;
  for (const finding of page.findings) {
    if (finding.status === A11yStatus.Failed) {
      lost += impactWeight(finding.impact);
    }
  }
  return Math.max(0, 100 - lost);
}

/**
 * The score of a site: the mean of its page scores, rounded to a whole number, so a small site and a large one compare.
 * A site with no page scores 0, because nothing was audited.
 * @param {object} site The site result.
 * @returns {number} The score, 0 to 100.
 */
export function siteScore(site) {
  if (site === null || typeof site !== "object" || !Array.isArray(site.pages)) {
    throw new TypeError("A site score needs the site result with its pages.");
  }
  if (site.pages.length === 0) {
    return 0;
  }

  const total = site.pages.reduce((sum, page) => sum + pageScore(page), 0);
  return Math.round(total / site.pages.length);
}

/**
 * The fingerprint of one finding: the SHA-256 of its rule id, page URL, selector path and snippet, so a baseline or a
 * report can recognize the same problem across runs. Two findings that differ only in line and column share a fingerprint,
 * because a page edit above them moves both.
 * @param {object} finding The finding.
 * @returns {string} The lower-case hex digest.
 */
export function fingerprint(finding) {
  if (finding === null || typeof finding !== "object") {
    throw new TypeError("A fingerprint needs the finding.");
  }
  for (const name of ["ruleId", "pageUrl", "path", "snippet"]) {
    if (typeof finding[name] !== "string" || finding[name].trim() === "") {
      throw new TypeError(`A fingerprint needs the finding's ${name}.`);
    }
  }

  return createHash("sha256")
    .update(`${finding.ruleId}|${finding.pageUrl}|${finding.path}|${finding.snippet}`, "utf8")
    .digest("hex");
}
