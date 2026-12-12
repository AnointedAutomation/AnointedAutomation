// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import test from "node:test";
import {
  buildReport,
  renderReportHtml,
  renderReportMarkdown,
  renderReportText,
} from "../src/index.js";
import {
  GENERATED_ON,
  cleanSite,
  eachImpactSite,
  oneMinorSite,
  onlyNeedsReviewSite,
  scriptInSnippetSite,
  tiedFixesSite,
  whereOrderSite,
} from "./report-sites.js";

/** Reads one expected report, copied from the .NET test fixtures. */
function snapshot(name) {
  return readFileSync(new URL(`./fixtures/reports/${name}`, import.meta.url), "utf8");
}

// Proves a site with no findings reads the same three ways, and the same as the .NET snapshot.
test("CleanSite_MatchesSnapshot", () => {
  const report = buildReport(cleanSite(), GENERATED_ON);

  assert.equal(renderReportHtml(report), snapshot("clean.html"));
  assert.equal(renderReportMarkdown(report), snapshot("clean.md"));
  assert.equal(renderReportText(report), snapshot("clean.txt"));
});

// Proves a finding of each impact gives four counts, four ranked fixes and one page section, as .NET writes it.
test("EachImpactLevel_MatchesSnapshot", () => {
  const report = buildReport(eachImpactSite(), GENERATED_ON);

  assert.equal(renderReportHtml(report), snapshot("each-impact.html"));
  assert.equal(renderReportMarkdown(report), snapshot("each-impact.md"));
  assert.equal(renderReportText(report), snapshot("each-impact.txt"));
});

// Proves a page with only needs-review items is listed with its sentence and the items under cannot check.
test("OnlyNeedsReview_MatchesSnapshot", () => {
  const report = buildReport(onlyNeedsReviewSite(), GENERATED_ON);

  assert.equal(renderReportHtml(report), snapshot("needs-review.html"));
  assert.equal(renderReportMarkdown(report), snapshot("needs-review.md"));
  assert.equal(renderReportText(report), snapshot("needs-review.txt"));
});

// Proves two groups with the same score are ranked by rule id, so the order never depends on insertion.
test("TopFixes_RankedByScoreThenId", () => {
  const report = buildReport(tiedFixesSite(), GENERATED_ON);

  assert.deepEqual(report.topFixes.map((fix) => fix.ruleId), ["area-alt", "aria-valid-attr"]);
  assert.equal(report.topFixes[0].occurrences, 1);
  assert.equal(report.topFixes[1].occurrences, 3);
});

// Proves one problem that is not urgent reads as a singular sentence and the fixes stay in one place.
test("Verdict_SingularForms", () => {
  const report = buildReport(oneMinorSite(), GENERATED_ON);

  assert.equal(report.verdict, "Your site has 1 problem that makes it hard for some visitors to use; it is not urgent.");
  assert.equal(report.counts[0].count, 0);
  assert.equal(report.counts[3].count, 1);
});

// Proves the place is the element text, then the heading above it, then the element HTML.
test("Where_UsesElementTextThenHeadingThenSnippet", () => {
  const report = buildReport(whereOrderSite(), GENERATED_ON);

  assert.deepEqual(report.pages[0].items.map((item) => item.where), [
    "Where: Give",
    "Where: Our team",
    "Where: <input type=\"email\" name=\"email\">",
  ]);
});

// Proves user text cannot inject markup into the HTML report.
test("UserText_HtmlEscaped", () => {
  const html = renderReportHtml(buildReport(scriptInSnippetSite(), GENERATED_ON));

  assert.ok(html.includes("Where: &lt;a href=&quot;/x&quot;&gt;&lt;script&gt;alert(1)&lt;/script&gt;&lt;/a&gt;"));
  assert.ok(!html.includes("<script>"));
});

// Proves user text cannot break the Markdown markup: every reserved character is escaped.
test("UserText_MarkdownEscaped", () => {
  const markdown = renderReportMarkdown(buildReport(scriptInSnippetSite(), GENERATED_ON));

  assert.ok(markdown.includes("Where: \\<a href=\"/x\"\\>\\<script\\>alert(1)\\</script\\>\\</a\\>"));
  assert.ok(markdown.includes("html \\> body \\> main \\> a:nth-of-type(1)"));
});

// Proves a report with no date, no site or a blank site URL fails fast instead of writing a wrong sentence.
test("BuildReport_InvalidInput_Throws", () => {
  assert.throws(() => buildReport(cleanSite(), "10/12/2026"), /yyyy-mm-dd/);
  assert.throws(() => buildReport(null, GENERATED_ON), /site result/);
  assert.throws(
    () => buildReport({ ...cleanSite(), siteUrl: " " }, GENERATED_ON),
    /site URL/,
  );
});
