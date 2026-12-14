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

// Proves an image button without alt text fails input-image-alt, because the alt is its only label.
test("ImageInputWithoutAlt_Fails", () => {
  assert.equal(findingsOf(evaluate(page("<main><form><input type=\"image\" src=\"go.png\"></form></main>")), "input-image-alt").length, 1);
});

// Proves an image SVG with no title or aria-label fails svg-name.
test("SvgWithImageRoleAndNoName_Fails", () => {
  assert.equal(findingsOf(evaluate(page("<main><svg role=\"img\"><path d=\"M0 0\"></path></svg></main>")), "svg-name").length, 1);
});

// Proves an iframe with a title passes frame-title and one without fails it.
test("FrameTitle_ReportsOnlyTheUntitledFrame", () => {
  const findings = findingsOf(evaluate(page("<main><iframe src=\"a.html\" title=\"Map\"></iframe><iframe src=\"b.html\"></iframe></main>")), "frame-title");

  assert.equal(findings.length, 1);
  assert.match(findings[0].snippet, /b\.html/);
});

// Proves a button whose only content is an image with alt text has a name and passes.
test("ButtonWithImageAlt_HasAName", () => {
  assert.deepEqual(findingsOf(evaluate(page("<main><button><img src=\"x.png\" alt=\"Search\"></button></main>")), "button-name"), []);
});

// Proves a value that is not a language tag fails html-lang, so lang="english" is not accepted.
test("PageWithWrongLang_Fails", () => {
  assert.equal(findingsOf(evaluate("<html lang=\"english\"><head><title>t</title></head><body><main>x</main></body></html>"), "html-lang").length, 1);
});

// Proves an empty heading fails empty-heading, because it adds nothing to the outline.
test("EmptyHeading_Fails", () => {
  assert.equal(findingsOf(evaluate(page("<main><h1>One</h1><h2></h2></main>")), "empty-heading").length, 1);
});

// Proves a scope attribute on a data cell fails scope-attr-valid, because HTML allows it on a header only.
test("ScopeOnADataCell_Fails", () => {
  const html = page("<main><table><tr><th scope=\"col\">Year</th></tr><tr><td scope=\"col\">2026</td></tr></table></main>");

  assert.equal(findingsOf(evaluate(html), "scope-attr-valid").length, 1);
});

// Proves a skip link that points at a real id passes bypass.
test("SkipLinkToRealId_Passes", () => {
  const html = page("<a href=\"#main\">Skip to content</a><nav><a href=\"/about\">About</a></nav><div id=\"main\">x</div>");

  assert.deepEqual(findingsOf(evaluate(html), "bypass"), []);
});

// Proves a form that asks for the same detail twice needs a person to look (WCAG 3.3.7).
test("RepeatedDetail_NeedsReview", () => {
  const html = page("<main><form><label for=\"a\">Email</label><input id=\"a\" type=\"email\" autocomplete=\"email\">"
    + "<label for=\"b\">Email again</label><input id=\"b\" type=\"email\" autocomplete=\"email\"></form></main>");
  const findings = findingsOf(evaluate(html), "redundant-entry");

  assert.equal(findings.length, 1);
  assert.equal(findings[0].status, A11yStatus.NeedsReview);
});

// Proves the registry finds every rule by id and returns the same rule object it lists.
test("Registry_FindsEveryRuleById", () => {
  for (const rule of ruleRegistry.allRules()) {
    assert.equal(ruleRegistry.find(rule.id), rule);
  }
});

// Proves a finding names the element's source line, so a report can point at the page.
test("Finding_CarriesTheSourceLine", () => {
  const html = "<html lang=\"en\"><head><title>t</title></head>\n<body><main>\n<img src=\"x.png\"></main></body></html>";
  const findings = findingsOf(evaluate(html), "img-alt");

  assert.equal(findings.length, 1);
  assert.equal(findings[0].line, 3);
});

// Proves an h4 straight after an h2 is a skipped level, and an h3 after an h2 is not.
test("H2ToH4_Fails_And_H2ToH3_Passes", () => {
  const skipped = findingsOf(evaluate(page("<main><h1>One</h1><h2>Two</h2><h4>Four</h4></main>")), "heading-order");
  const stepped = findingsOf(evaluate(page("<main><h1>One</h1><h2>Two</h2><h3>Three</h3></main>")), "heading-order");

  assert.equal(skipped.length, 1);
  assert.match(skipped[0].message, /skips a level/);
  assert.deepEqual(stepped, []);
});

// Proves an inline width of 20 pixels fails target-size with the measured size in the message.
test("InlineWidth20px_Fails", () => {
  const findings = findingsOf(evaluate(page("<main><a href=\"/a\" style=\"width:20px;height:30px\">A</a></main>")), "target-size");

  assert.equal(findings.length, 1);
  assert.equal(findings[0].status, A11yStatus.Failed);
  assert.match(findings[0].message, /20 pixels wide/);
});

// Proves maximum-scale=1 fails meta-viewport with the critical impact WCAG 1.4.4 carries.
test("MaximumScale1_Fails", () => {
  const html = "<html lang=\"en\"><head><meta name=\"viewport\" content=\"width=device-width, maximum-scale=1\">"
    + "<title>t</title></head><body><main>x</main></body></html>";
  const findings = findingsOf(evaluate(html), "meta-viewport");

  assert.equal(findings.length, 1);
  assert.equal(findings[0].impact, A11yImpact.Critical);
});

// Proves autocomplete="off" on a password field fails, and no token only asks a person to look.
test("PasswordAutocompleteOff_Fails", () => {
  const off = findingsOf(evaluate(page("<main><label for=\"p\">Password</label><input id=\"p\" type=\"password\" autocomplete=\"off\">")), "accessible-authentication");
  const missing = findingsOf(evaluate(page("<main><label for=\"p\">Password</label><input id=\"p\" type=\"password\">")), "accessible-authentication");

  assert.equal(off.length, 1);
  assert.equal(off[0].status, A11yStatus.Failed);
  assert.equal(missing.length, 1);
  assert.equal(missing[0].status, A11yStatus.NeedsReview);
});

// Proves a site of one page cannot show a consistent help link, so consistent-help asks a person.
test("SinglePage_NeedsReview", () => {
  const findings = evaluateSite([{
    context: { pageUrl: "https://example.com/", truncated: false },
    html: page("<main><h1>x</h1><a href=\"/help\">Help</a></main>"),
  }]).filter((finding) => finding.ruleId === "consistent-help");

  assert.equal(findings.length, 1);
  assert.equal(findings[0].status, A11yStatus.NeedsReview);
});

// Proves a site with no help link on any page asks a person to look, because WCAG 3.2.6 then may not apply.
test("EvaluateSite_NoHelpOnAnyPage_NeedsReview", () => {
  const home = page("<main><a href=\"/\">Home</a></main>");
  const findings = evaluateSite([
    { context: { pageUrl: "https://example.com/", truncated: false }, html: home },
    { context: { pageUrl: "https://example.com/about", truncated: false }, html: home },
  ]).filter((finding) => finding.ruleId === "consistent-help");

  assert.equal(findings.length, 1);
  assert.equal(findings[0].status, A11yStatus.NeedsReview);
});

// Proves a page entry with no HTML is refused instead of read, so a caller error is not hidden.
test("EvaluateSite_NullHtml_Throws", () => {
  assert.throws(() => evaluateSite([
    { context: { pageUrl: "https://example.com/", truncated: false }, html: null },
  ]), TypeError);
});

// Proves a page with two failing images gives two findings, one per element, in document order.
test("EvaluatePage_ReportsOneFindingPerElement", () => {
  const html = "<html lang=\"en\"><head><title>t</title></head><body><main><img src=\"a.png\"><img src=\"b.png\"></main></body></html>";
  const findings = findingsOf(evaluate(html), "img-alt");

  assert.equal(findings.length, 2);
  assert.ok(findings[0].line <= findings[1].line);
});

// Proves each needs-review rule reports at least one review finding on its fail page, so the fail half is real.
test("NeedsReviewRule_FailFixture_AtLeastOneNeedsReview", () => {
  const reviewOnly = ["region", "table-caption", "link-in-text-block", "redundant-entry", "focus-not-obscured", "dragging-movements"];

  for (const ruleId of reviewOnly) {
    const html = readFileSync(new URL(`../../../fixtures/a11y-audit/rules/${ruleId}/fail.html`, import.meta.url), "utf8");
    const reviews = evaluate(html)
      .filter((finding) => finding.ruleId === ruleId && finding.status === A11yStatus.NeedsReview);
    assert.ok(reviews.length >= 1, `The rule '${ruleId}' reported no needs-review finding on its fail page.`);
  }
});
