// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import test from "node:test";
import {
  A11yLevel,
  A11ySource,
  A11yStatus,
  AxeImportError,
  auditPages,
  mergeAxeResults,
  parseAxeResults,
  resetLogger,
  setLogger,
} from "../src/index.js";

/** The URL the single-result fixture was run on. */
const SITE_URL = "https://example.com/";

/** Reads one hand-written axe fixture. */
function fixture(name) {
  return readFileSync(new URL(`./fixtures/axe/${name}`, import.meta.url), "utf8");
}

/** Audits one page in hand, so a merge test never touches the network. */
function site(html) {
  return auditPages(SITE_URL, [{ url: SITE_URL, html }]);
}

/** The rule, path and source of every finding of every page, so two merges can be compared. */
function sequence(merged) {
  return merged.pages.flatMap((page) => page.findings.map((finding) => `${finding.ruleId}|${finding.path}|${finding.source}`));
}

// Proves a violation becomes a Failed finding that names its rule, criterion, level and source.
test("Parse_SingleResult_ViolationBecomesFailed", () => {
  const [page] = parseAxeResults(fixture("single.json"), "single.json");

  const finding = page.findings.find((entry) => entry.ruleId === "axe/color-contrast");
  assert.equal(finding.status, A11yStatus.Failed);
  assert.equal(finding.impact, 3);
  assert.equal(finding.source, A11ySource.Axe);
  assert.equal(finding.pageUrl, SITE_URL);
  assert.equal(finding.path, "main > p.muted");
  assert.equal(finding.line, 1);
  assert.equal(finding.column, 1);
  assert.equal(finding.message, "Fix any of the following:");

  const rule = page.importedRules.find((entry) => entry.id === "axe/color-contrast");
  assert.deepEqual(rule.criteria, ["1.4.3"]);
  assert.equal(rule.level, A11yLevel.AA);
});

// Proves an array of results gives one page result per page, in file order, so two runs read the same sequence.
test("Parse_Array_OneResultPerPage", () => {
  const pages = parseAxeResults(fixture("array.json"), "array.json");

  assert.equal(pages.length, 2);
  assert.equal(pages[0].url, SITE_URL);
  assert.equal(pages[1].url, "https://example.com/about");
});

// Proves an incomplete item becomes a NeedsReview finding, so a check axe could not decide asks a person.
test("Parse_Incomplete_BecomesNeedsReview", () => {
  const [page] = parseAxeResults(fixture("single.json"), "single.json");

  const finding = page.findings.find((entry) => entry.ruleId === "axe/scrollable-region-focusable");
  assert.equal(finding.status, A11yStatus.NeedsReview);
  assert.equal(finding.impact, 3);
});

// Proves the wcag1410 tag maps to criterion 1.4.10, so a four-digit tag is not read as 1.4.1.
test("Parse_Wcag1410Tag_MapsTo1_4_10", () => {
  const pages = parseAxeResults(fixture("array.json"), "array.json");

  const rule = pages[1].importedRules.find((entry) => entry.id === "axe/resize-text");
  assert.deepEqual(rule.criteria, ["1.4.10"]);
  assert.equal(rule.level, A11yLevel.AA);
});

// Proves a best-practice result with no WCAG tag is kept, with no criterion and no conformance level.
test("Parse_BestPracticeOnly_KeptWithNoCriteria", () => {
  const [page] = parseAxeResults(fixture("best-practice.json"), "best-practice.json");

  assert.equal(page.findings.length, 1);
  assert.equal(page.findings[0].ruleId, "axe/region");
  assert.equal(page.importedRules.length, 1);
  assert.deepEqual(page.importedRules[0].criteria, []);
  assert.equal(page.importedRules[0].level, A11yLevel.None);
});

// Proves an unknown axe id with no impact becomes a Minor finding that says axe gave no impact.
test("Parse_NullImpactUnknownId_MinorWithNote", () => {
  const [page] = parseAxeResults(fixture("best-practice.json"), "best-practice.json");

  const finding = page.findings[0];
  assert.equal(finding.impact, 1);
  assert.ok(finding.message.endsWith(" (axe gave no impact)"));
});

// Proves malformed JSON fails with a clear error that names the file, instead of reading as no findings. Node's
// JSON.parse reports no line or byte, so the message carries the engine's own words and the file name.
test("Parse_Malformed_ThrowsWithFileName", () => {
  assert.throws(
    () => parseAxeResults(fixture("malformed.json"), "malformed.json"),
    (error) => error instanceof AxeImportError
      && /malformed\.json/.test(error.message)
      && /not valid JSON/.test(error.message),
  );
});

// Proves an axe finding that duplicates a native finding on the same element becomes one finding with source Both.
test("Merge_DuplicateOfNative_SingleFindingSourceBoth", () => {
  const merged = mergeAxeResults(
    site(fixture("duplicate-with-native.html")),
    parseAxeResults(fixture("duplicate-with-native.json"), "duplicate-with-native.json"),
  );

  const finding = merged.pages[0].findings.find((entry) => entry.ruleId === "img-alt");
  assert.equal(finding.source, A11ySource.Both);
  assert.equal(merged.pages[0].findings.some((entry) => entry.ruleId === "axe/image-alt"), false);
});

// Proves an axe result for a page the crawl did not read is added as a new page.
test("Merge_UnknownPage_AddedAsNewPage", () => {
  const audited = site("<html lang=\"en\"><head><title>Home</title></head><body><main><h1>Home</h1></main></body></html>");

  const merged = mergeAxeResults(audited, parseAxeResults(fixture("array.json"), "array.json"));

  assert.equal(merged.pages.length, 2);
  assert.equal(merged.pages[1].url, "https://example.com/about");
  assert.equal(merged.pages[1].findings[0].ruleId, "axe/resize-text");
});

// Proves two merges of the same files give the same order, so a report and a gate see the same run twice.
test("Merge_TwoRuns_IdenticalOrder", () => {
  const audited = site("<html lang=\"en\"><head><title>Home</title></head><body><main><h1>Home</h1></main></body></html>");
  const imports = [
    ...parseAxeResults(fixture("single.json"), "single.json"),
    ...parseAxeResults(fixture("array.json"), "array.json"),
  ];

  const first = sequence(mergeAxeResults(audited, imports));
  const second = sequence(mergeAxeResults(audited, imports));

  assert.deepEqual(first, [
    "axe/color-contrast|main > p.muted|2",
    "axe/scrollable-region-focusable|div.scroll|2",
    "axe/image-alt|main > img|2",
    "axe/resize-text|main > p|2",
  ]);
  assert.deepEqual(first, second);
});

// Proves a catch writes its log line at Warning with the id of the call before it handles the failure.
test("Parse_InvalidJson_LogsAWarningBeforeItThrows", () => {
  const lines = [];
  setLogger((level, id) => lines.push([level, id]));
  try {
    assert.throws(() => parseAxeResults("not json", "results.json"), AxeImportError);
  } finally {
    resetLogger();
  }

  assert.deepEqual(lines, [["warning", "axe.parseAxeResults"]]);
});
