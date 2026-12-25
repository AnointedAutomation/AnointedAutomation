// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import test from "node:test";
import { SARIF_VERSION, toSarif } from "../src/index.js";
import { cleanSite, eachImpactSite, onlyNeedsReviewSite, scriptInSnippetSite } from "./report-sites.js";

/** Reads one SARIF snapshot, written by the .NET writer. */
function snapshot(name) {
  return readFileSync(new URL(`./fixtures/reports/${name}`, import.meta.url), "utf8");
}

// Proves the SARIF bytes of each fixed site equal the document the .NET writer produced for the same site.
test("Sarif_MatchesDotNetSnapshot", () => {
  assert.equal(toSarif(cleanSite()), snapshot("clean.sarif"));
  assert.equal(toSarif(eachImpactSite()), snapshot("each-impact.sarif"));
  assert.equal(toSarif(onlyNeedsReviewSite()), snapshot("needs-review.sarif"));
});

// Proves a SARIF document carries every finding once, with the impact mapped to the SARIF level.
test("Sarif_OneResultPerFindingWithLevel", () => {
  const sarif = JSON.parse(toSarif(eachImpactSite()));
  const run = sarif.runs[0];

  assert.equal(sarif.version, SARIF_VERSION);
  assert.equal(run.tool.driver.name, "AnointedAutomation.A11yAudit");
  assert.deepEqual(run.results.map((result) => result.level), ["error", "error", "warning", "note"]);
  assert.deepEqual(run.tool.driver.rules.map((rule) => rule.id), ["form-label", "heading-order", "img-alt", "link-in-text-block"]);
  assert.deepEqual(run.tool.driver.rules.find((rule) => rule.id === "img-alt").properties.wcagCriteria, ["1.1.1"]);
  assert.equal(run.results[0].locations[0].physicalLocation.region.startLine, 12);
});

// Proves a finding that needs review is a note, so it can never block a build.
test("Sarif_NeedsReviewIsNote", () => {
  const run = JSON.parse(toSarif(onlyNeedsReviewSite())).runs[0];

  assert.deepEqual(run.results.map((result) => result.level), ["note", "note"]);
  assert.deepEqual(run.results.map((result) => result.properties.status), ["NeedsReview", "NeedsReview"]);
});

// Proves an imported axe rule gets a rule entry without a help page, and the snippet is JSON-escaped as .NET does it.
test("Sarif_ImportedRuleHasNoHelpAndEscapesLikeDotNet", () => {
  const site = scriptInSnippetSite();
  site.pages[0].findings[0] = {
    ...site.pages[0].findings[0],
    ruleId: "axe/color-contrast",
    snippet: "<a href=\"/x\">",
  };

  const document = toSarif(site);
  const run = JSON.parse(document).runs[0];
  const rule = run.tool.driver.rules.find((entry) => entry.id === "axe/color-contrast");

  assert.equal(rule.shortDescription.text, "Imported axe-core rule axe/color-contrast");
  assert.equal(rule.help, undefined);
  assert.ok(document.includes("\\u003Ca href=\\u0022/x\\u0022\\u003E"));
  assert.equal(run.results[0].properties.snippet, "<a href=\"/x\">");
});

// Proves every jsonString branch matches the .NET JSON writer: the six short escapes, the six named Unicode
// escapes, the \u fallback for control and non-ASCII units, and the printable pass-through.
test("Sarif_EscapesEveryStringBranchLikeDotNet", () => {
  const cases = [
    ["backslash", "zq1\\zq2", String.raw`zq1\\zq2`],
    ["line feed", "zq1\nzq2", String.raw`zq1\nzq2`],
    ["carriage return", "zq1\rzq2", String.raw`zq1\rzq2`],
    ["tab", "zq1\tzq2", String.raw`zq1\tzq2`],
    ["backspace", "zq1\bzq2", String.raw`zq1\bzq2`],
    ["form feed", "zq1\fbzq2", String.raw`zq1\fbzq2`],
    ["plus", "zq1+zq2", String.raw`zq1\u002Bzq2`],
    ["ampersand", "zq1&zq2", String.raw`zq1\u0026zq2`],
    ["apostrophe", "zq1'zq2", String.raw`zq1\u0027zq2`],
    ["less than", "zq1<zq2", String.raw`zq1\u003Czq2`],
    ["greater than", "zq1>zq2", String.raw`zq1\u003Ezq2`],
    ["double quote", "zq1\"zq2", String.raw`zq1\u0022zq2`],
    ["control one", "zq1\u0001zq2", String.raw`zq1\u0001zq2`],
    ["non-ASCII e acute", "zq1ézq2", String.raw`zq1\u00E9zq2`],
    ["delete", "zq1\u007Fzq2", String.raw`zq1\u007Fzq2`],
    ["tilde prints as itself", "zq1~zq2", String.raw`zq1~zq2`],
    ["slash prints as itself", "zq1/zq2", String.raw`zq1/zq2`],
  ];

  for (const [name, snippet, expected] of cases) {
    const site = scriptInSnippetSite();
    site.pages[0].findings[0].snippet = snippet;
    const document = toSarif(site);
    const run = JSON.parse(document).runs[0];
    assert.equal(run.results[0].properties.snippet, snippet, `${name}: the document must round-trip the snippet`);
    assert.ok(document.includes(`"${expected}"`), `${name}: the document must escape it as ${expected}`);
  }
});
