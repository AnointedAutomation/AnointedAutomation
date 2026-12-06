// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import {
  LlmsLink,
  LlmsSiteModel,
  buildLlmsFullTxt,
  buildLlmsJson,
  buildLlmsTxt,
  validateLlms,
} from "../src/llms.js";
import { SeoSeverity } from "../src/severity.js";

function sample() {
  const model = new LlmsSiteModel("Anointed Automation", "Open source libraries.", "Stewarded by Alexander Fields.");
  model.fullTextUrl = "https://example.com/llms-full.txt";
  model.addSection("Libraries").add("SSO", "https://example.com/sso", "Sign in with Anointed Automation.");
  return model;
}

test("llms.txt follows the llmstxt.org shape", () => {
  const expected =
    "# Anointed Automation\n" +
    "\n> Open source libraries.\n" +
    "\nStewarded by Alexander Fields.\n" +
    "\nFull text: [llms-full.txt](https://example.com/llms-full.txt)\n" +
    "\n## Libraries\n" +
    "- [SSO](https://example.com/sso): Sign in with Anointed Automation.\n";
  assert.equal(buildLlmsTxt(sample()), expected);
});

test("the title is required", () => {
  assert.throws(() => new LlmsSiteModel("   "), TypeError);
  assert.throws(() => new LlmsLink(" ", "https://example.com"), TypeError);
});

test("a relative link is an error", () => {
  const model = new LlmsSiteModel("Site");
  model.addSection("Pages").add("About", "/about", "Who we are.");

  const report = validateLlms(model);

  assert.ok(report.findings.some((finding) => finding.code === "llms.link.url"));
  assert.equal(report.passed, false);
});

test("a missing summary and empty section are reported", () => {
  const report = validateLlms(new LlmsSiteModel("Site"));

  assert.ok(report.findings.some((finding) => finding.code === "llms.summary.missing" && finding.severity === SeoSeverity.Info));
  assert.ok(report.findings.some((finding) => finding.code === "llms.sections.empty"));
});

test("a valid model passes", () => {
  const report = validateLlms(sample());

  assert.equal(report.passed, true);
  assert.equal(report.findings.length, 0);
  assert.equal(report.score, 100);
});

test("link text is escaped and a description is collapsed to one line", () => {
  const model = new LlmsSiteModel("Site");
  model.addSection("Pages").add("Docs [v2]", "https://example.com/docs", "Line one\nline two.");

  const text = buildLlmsTxt(model);

  assert.ok(text.includes("- [Docs \\[v2\\]](https://example.com/docs): Line one line two.\n"));
});

test("a URL with parentheses is wrapped", () => {
  const model = new LlmsSiteModel("Site");
  model.addSection("Pages").add("Wiki", "https://example.com/a_(b)");

  const text = buildLlmsTxt(model);

  assert.ok(text.includes("- [Wiki](<https://example.com/a_(b)>)\n"));
});

test("llms-full.txt keeps every page and its content", () => {
  const model = sample();
  model.sections[0].add(new LlmsLink("Guide", "https://example.com/guide", "The guide.", "# Guide\nBody text."));

  const text = buildLlmsFullTxt(model);

  assert.ok(text.includes("- [SSO](https://example.com/sso): Sign in with Anointed Automation.\n"));
  assert.ok(text.includes("- [Guide](https://example.com/guide): The guide.\n\n    # Guide\n    Body text.\n"));
  assert.ok(!text.includes("llms-full.txt"));
});

test("llms.json carries sections and links", () => {
  const json = JSON.parse(buildLlmsJson(sample()));

  assert.equal(json.title, "Anointed Automation");
  assert.equal(json.fullTextUrl, "https://example.com/llms-full.txt");
  assert.equal(json.sections[0].title, "Libraries");
  assert.deepEqual(json.sections[0].links[0], {
    name: "SSO",
    url: "https://example.com/sso",
    description: "Sign in with Anointed Automation.",
  });
});

test("llms.json escapes quotes", () => {
  const json = JSON.parse(buildLlmsJson(new LlmsSiteModel('A "quoted" site', 'One "quote".')));

  assert.equal(json.title, 'A "quoted" site');
});

test("a section without links is warned", () => {
  const model = new LlmsSiteModel("Site", "Summary.");
  model.addSection("Empty");

  const report = validateLlms(model);

  assert.ok(report.findings.some((finding) => finding.code === "llms.section.empty"));
  assert.ok(report.findings.some((finding) => finding.code === "llms.links.empty"));
});
