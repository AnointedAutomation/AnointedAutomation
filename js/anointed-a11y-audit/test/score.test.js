// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { SCORE_WEIGHTS, fingerprint, impactWeight, pageScore, siteScore } from "../src/index.js";
import { cleanSite, eachImpactSite, onlyNeedsReviewSite } from "./report-sites.js";

// Proves the documented weights are the ones the score uses, from critical down to minor.
test("ScoreWeights_AreTheDocumentedOnes", () => {
  assert.deepEqual(SCORE_WEIGHTS, { critical: 10, serious: 5, moderate: 2, minor: 1 });
  assert.equal(impactWeight(4), 10);
  assert.equal(impactWeight(3), 5);
  assert.equal(impactWeight(2), 2);
  assert.equal(impactWeight(1), 1);
});

// Proves a page loses the weight of each failed finding: 100 - (10 + 5 + 2 + 1) for one of each impact.
test("PageScore_SubtractsWeightedFailures", () => {
  assert.equal(pageScore(eachImpactSite().pages[0]), 82);
});

// Proves a page never scores below 0, however many problems it has.
test("PageScore_NeverBelowZero", () => {
  const heavy = {
    ...eachImpactSite().pages[0],
    findings: Array.from({ length: 20 }, () => ({ ...eachImpactSite().pages[0].findings[0] })),
  };

  assert.equal(pageScore(heavy), 0);
});

// Proves a finding that needs review does not lower the score, because no rule called it a failure.
test("PageScore_NeedsReviewDoesNotLowerIt", () => {
  assert.equal(pageScore(onlyNeedsReviewSite().pages[0]), 100);
});

// Proves a clean page scores 100.
test("PageScore_CleanPageIs100", () => {
  assert.equal(pageScore(cleanSite().pages[0]), 100);
});

// Proves the site score is the mean of its page scores, rounded, so a small and a large site compare.
test("SiteScore_IsTheMeanOfPageScores", () => {
  const clean = cleanSite();
  const each = eachImpactSite();
  const pages = [...clean.pages, ...each.pages];
  const site = { ...clean, pages, pagesAudited: pages.length };
  const scores = pages.map((page) => pageScore(page));
  const expected = Math.round(scores.reduce((total, score) => total + score, 0) / scores.length);

  assert.equal(siteScore(site), expected);
  assert.ok(scores.includes(82));
  assert.ok(expected < 100 && expected > 82);
});

// Proves a site with no page scores 0, because nothing was audited.
test("SiteScore_NoPage_ScoresZero", () => {
  assert.equal(siteScore({ ...cleanSite(), pages: [], pagesAudited: 0 }), 0);
});

// Proves a fingerprint is the same for the same problem on two runs and differs for another rule, page or path.
test("Fingerprint_IsStableAndSpecific", () => {
  const finding = eachImpactSite().pages[0].findings[0];
  const first = fingerprint(finding);
  const second = fingerprint(finding);

  assert.equal(first, second);
  assert.match(first, /^[0-9a-f]{64}$/);
  assert.notEqual(fingerprint({ ...finding, ruleId: "another-rule" }), first);
  assert.notEqual(fingerprint({ ...finding, path: "html > body > div:nth-of-type(9)" }), first);
  assert.notEqual(fingerprint({ ...finding, snippet: "<img src=\"/other.png\">" }), first);
});

// Proves two findings that differ only in line and column share a fingerprint, so an edit above them does not make a new problem.
test("Fingerprint_IgnoresLineAndColumn", () => {
  const finding = eachImpactSite().pages[0].findings[0];

  assert.equal(fingerprint({ ...finding, line: 1, column: 1 }), fingerprint({ ...finding, line: 99, column: 42 }));
});

// Proves a fingerprint without its rule id is refused and names the field, so nothing hashes a broken finding.
test("Fingerprint_MissingField_Throws", () => {
  assert.throws(() => fingerprint({ pageUrl: "https://example.com/", path: "html", snippet: "<img>" }), /ruleId/);
});
