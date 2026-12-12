// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import test from "node:test";
import { A11yImpact, A11yStatus, auditPages, evaluatePage, evaluateSite, ruleRegistry } from "../src/index.js";

/** Reads one fixture page. */
function fixture(name) {
  return readFileSync(new URL(`./fixtures/${name}`, import.meta.url), "utf8");
}

/** Wraps a body in a valid page, so a rule is tested without the noise of a missing title or lang. */
function page(body) {
  return `<html lang="en"><head><title>Test page</title></head><body>${body}</body></html>`;
}

/** Runs every page rule on one page. */
function evaluate(html) {
  return evaluatePage(html, { pageUrl: "https://example.com/", truncated: false });
}

/** Keeps the findings of one rule. */
function findingsOf(findings, ruleId) {
  return findings.filter((finding) => finding.ruleId === ruleId);
}

// Proves an image without alt text fails img-alt with the critical impact WCAG 1.1.1 carries.
test("an image without alt text fails img-alt", () => {
  const findings = findingsOf(evaluate(page("<main><img src=\"photo.jpg\"></main>")), "img-alt");

  assert.equal(findings.length, 1);
  assert.equal(findings[0].impact, A11yImpact.Critical);
  assert.match(findings[0].message, /photo\.jpg/);
});

// Proves alt="" counts as a decision, so a decorative image does not fail.
test("an image with an empty alt passes", () => {
  assert.deepEqual(findingsOf(evaluate(page("<main><img src=\"line.png\" alt=\"\"></main>")), "img-alt"), []);
});

// Proves an image link with no alt text fails link-name, because the link says nothing.
test("an image link without alt text fails link-name", () => {
  assert.equal(findingsOf(evaluate(page("<main><a href=\"/home\"><img src=\"home.png\"></a></main>")), "link-name").length, 1);
});

// Proves a button with no text fails button-name.
test("a button without a name fails", () => {
  assert.equal(findingsOf(evaluate(page("<main><button><span></span></button></main>")), "button-name").length, 1);
});

// Proves an input with no label fails form-control-label and a wrapping label passes.
test("a form field needs a label", () => {
  assert.equal(findingsOf(evaluate(page("<main><form><input type=\"text\"></form></main>")), "form-control-label").length, 1);
  assert.deepEqual(findingsOf(evaluate(page("<main><form><label>Name <input type=\"text\"></label></form></main>")), "form-control-label"), []);
});

// Proves a page with no lang fails html-lang, because a screen reader cannot pick a voice.
test("a page without lang fails", () => {
  assert.equal(findingsOf(evaluate("<html><head><title>t</title></head><body><main>x</main></body></html>"), "html-lang").length, 1);
});

// Proves a page with no title fails page-title.
test("a page without a title fails", () => {
  assert.equal(findingsOf(evaluate("<html lang=\"en\"><head></head><body><main>x</main></body></html>"), "page-title").length, 1);
});

// Proves a heading that jumps from h2 to h4 fails heading-order on the h4.
test("a heading that skips a level fails", () => {
  const findings = findingsOf(evaluate(page("<main><h1>One</h1><h2>Two</h2><h4>Four</h4></main>")), "heading-order");

  assert.equal(findings.length, 1);
  assert.match(findings[0].message, /h4/);
});

// Proves a page with no main landmark fails landmark-one-main.
test("a page without a main landmark fails", () => {
  assert.equal(findingsOf(evaluate(page("<div>content</div>")), "landmark-one-main").length, 1);
});

// Proves an id used twice fails duplicate-id on both elements.
test("a duplicate id fails on every use", () => {
  assert.equal(findingsOf(evaluate(page("<main><label for=\"x\">A</label><input id=\"x\"><input id=\"x\"></main>")), "duplicate-id").length, 2);
});

// Proves a page with no main landmark and no skip link fails bypass.
test("a page with a menu and no skip link fails", () => {
  assert.equal(findingsOf(evaluate(page("<nav><a href=\"/about\">About</a></nav><div>x</div>")), "bypass").length, 1);
});

// Proves target-size asks a person to look at a target sized in a unit HTML cannot measure.
test("target size needs a person to look", () => {
  const findings = findingsOf(evaluate(page("<main><p><a href=\"/a\" style=\"width:2em\">A</a></p></main>")), "target-size");

  assert.equal(findings.length, 1);
  assert.equal(findings[0].status, A11yStatus.NeedsReview);
});

// Proves a password field that blocks autofill needs a person to look (WCAG 3.3.8).
test("a password field without autocomplete needs a person to look", () => {
  const findings = findingsOf(evaluate(page("<main><form><label for=\"p\">Password</label><input id=\"p\" type=\"password\"></form></main>")), "accessible-authentication");

  assert.equal(findings.length, 1);
  assert.equal(findings[0].status, A11yStatus.NeedsReview);
});

// Proves a hidden element is never reported, so a menu kept for the next screen does not fail.
test("a hidden image is not reported", () => {
  assert.deepEqual(findingsOf(evaluate(page("<main><img src=\"x.png\" aria-hidden=\"true\"></main>")), "img-alt"), []);
});

// Proves every registered rule names a criterion, level, impact, help text and help URL, so a new rule cannot ship bare.
test("every rule is fully declared", () => {
  const rules = ruleRegistry.allRules();

  assert.ok(rules.length > 0);
  const ids = new Set();
  for (const rule of rules) {
    assert.ok(!ids.has(rule.id), `The rule id '${rule.id}' is registered twice.`);
    ids.add(rule.id);
    assert.ok(rule.criteria.length > 0);
    assert.notEqual(rule.level, 0);
    assert.notEqual(rule.impact, 0);
    assert.notEqual(rule.help.trim(), "");
    assert.ok(rule.helpUrl.startsWith("https://www.w3.org/WAI/WCAG22/Understanding/"));
  }
});

// Proves the good fixture fails no rule and only asks a person to check the target size, so no rule fires on a clean page.
test("the good fixture fails no rule", () => {
  const findings = evaluate(fixture("good.html"));

  assert.deepEqual(findings.filter((finding) => finding.status === A11yStatus.Failed), []);
  assert.equal(findings.filter((finding) => finding.status === A11yStatus.NeedsReview).length, 1);
});

// Proves a site where one page offers a help link and another does not fails consistent-help on the page without it.
test("the site rule reports the page without the help link", () => {
  const findings = evaluateSite([
    { context: { pageUrl: "https://example.com/", truncated: false }, html: page("<main><a href=\"/help\">Help</a></main>") },
    { context: { pageUrl: "https://example.com/about", truncated: false }, html: page("<main><a href=\"/\">Home</a></main>") },
  ]);

  assert.equal(findings.length, 1);
  assert.equal(findings[0].ruleId, "consistent-help");
  assert.equal(findings[0].pageUrl, "https://example.com/about");
});

// Proves a whole-site audit of pages in hand writes the counts a report needs, so the offline path works without a fetch.
test("auditPages counts the problems of pages in hand", () => {
  const site = auditPages("https://example.com/", [
    { url: "https://example.com/", html: fixture("broken.html") },
    { url: "https://example.com/good", html: fixture("good.html") },
  ]);

  assert.equal(site.pagesAudited, 2);
  assert.equal(site.pagesFailed, 0);
  assert.ok(site.failedByImpact.critical >= 1);
  assert.equal(site.failedByImpact.critical + site.failedByImpact.serious + site.failedByImpact.moderate + site.failedByImpact.minor,
    site.pages.flatMap((entry) => entry.findings).length + site.siteFindings.length - site.needsReviewCount);
});
