// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { BASELINE_VERSION, baselineFromFindings, baselineFromSite, parseBaseline } from "../src/index.js";
import { cleanSite, eachImpactSite, onlyNeedsReviewSite, tiedFixesSite } from "./report-sites.js";

// Proves a baseline written from a run reads back with the same count and accepts its own findings.
test("Baseline_RoundTrips", () => {
  const site = eachImpactSite();
  const written = baselineFromSite(site);
  const read = parseBaseline(written.toJson());

  assert.equal(read.count, written.count);
  assert.equal(read.count, site.pages[0].findings.length);
  for (const finding of site.pages[0].findings) {
    assert.ok(read.contains(finding), `the baseline accepts ${finding.ruleId}`);
  }
});

// Proves a finding of another rule, page or path is not accepted, so a baseline never hides a new problem.
test("Baseline_AcceptsOnlyTheSameRulePageAndPath", () => {
  const site = tiedFixesSite();
  const baseline = baselineFromSite(site);
  const accepted = site.pages[0].findings[0];

  assert.ok(baseline.contains(accepted));
  assert.equal(baseline.contains({ ...accepted, ruleId: "another-rule" }), false);
  assert.equal(baseline.contains({ ...accepted, pageUrl: "https://example.com/other" }), false);
  assert.equal(baseline.contains({ ...accepted, path: "html > body > div:nth-of-type(9)" }), false);
});

// Proves a finding that needs review does not enter the baseline, because no rule decided it is a failure.
test("BaselineFromSite_CountsOnlyFailedFindings", () => {
  const baseline = baselineFromSite(onlyNeedsReviewSite());

  assert.equal(baseline.count, 0);
  assert.equal(parseBaseline(baseline.toJson()).count, 0);
});

// Proves the baseline JSON is sorted and stable, so a commit diff shows only a real change.
test("BaselineFromFindings_IsSortedAndStable", () => {
  const findings = [...eachImpactSite().pages[0].findings].reverse();
  const first = baselineFromFindings(findings).toJson();
  const second = baselineFromFindings(findings).toJson();
  const entries = JSON.parse(first).findings;

  assert.equal(first, second);
  assert.equal(JSON.parse(first).version, BASELINE_VERSION);
  const sorted = [...entries].sort((left, right) => {
    const leftKey = `${left.ruleId}|${left.pageUrl}|${left.path}`;
    const rightKey = `${right.ruleId}|${right.pageUrl}|${right.path}`;
    return leftKey < rightKey ? -1 : leftKey > rightKey ? 1 : 0;
  });
  assert.deepEqual(entries, sorted);
});

// Proves a baseline of another version is refused instead of being read as the current one.
test("ParseBaseline_WrongVersion_Throws", () => {
  assert.throws(() => parseBaseline('{"version":2,"findings":[]}'), /version/);
});

// Proves malformed JSON is refused and says why.
test("ParseBaseline_NotJson_Throws", () => {
  assert.throws(() => parseBaseline("{ not json"), /not valid JSON/);
});

// Proves a baseline entry without a page URL is refused and names the missing field.
test("ParseBaseline_MissingField_Throws", () => {
  assert.throws(() => parseBaseline('{"version":1,"findings":[{"ruleId":"img-alt","path":"html"}]}'), /pageUrl/);
});

// Proves a finding without its own page URL is refused instead of borrowing the site URL, so the written key and the
// looked-up key can never differ.
test("BaselineFromFindings_MissingPageUrl_Throws", () => {
  const finding = eachImpactSite().pages[0].findings[0];
  const { pageUrl, ...withoutPageUrl } = finding;

  assert.equal(pageUrl, "https://example.com/");
  assert.throws(() => baselineFromFindings([withoutPageUrl]), /pageUrl/);
});

// Proves a baseline of a clean site accepts nothing, so it cannot hide a later problem.
test("BaselineOfCleanSite_AcceptsNothing", () => {
  const baseline = baselineFromSite(cleanSite());

  assert.equal(baseline.count, 0);
  assert.equal(parseBaseline(baseline.toJson()).count, 0);
});
