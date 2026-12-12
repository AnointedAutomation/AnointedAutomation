// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { A11yStatus, evaluatePage } from "../src/index.js";

/** The page URL every test reports, so no test depends on the network. */
const PAGE_URL = "https://example.org/rules";

/** Runs every page rule on one page and keeps the findings of one rule. */
function findings(ruleId, html) {
  return evaluatePage(html, { pageUrl: PAGE_URL, truncated: false })
    .filter((finding) => finding.ruleId === ruleId);
}

// Proves aria-labelledby joins the text of its ids in the order it names them, so a name built from two ids holds both.
test("LabelledByChain_JoinsTexts", () => {
  const html = "<html lang=\"en\"><head><title>T</title></head><body><span id=\"a\">First</span>"
    + "<span id=\"b\">Second</span><div role=\"button\" id=\"x\" aria-labelledby=\"a b\">First Second</div></body></html>";

  assert.deepEqual(findings("label-content-name-mismatch", html), []);
});

// Proves a wrapping label names the input it holds, so a field without an id is not reported as unlabelled.
test("WrappingLabel_NamesInput", () => {
  const html = "<html lang=\"en\"><head><title>T</title></head><body><form>"
    + "<label>Query <input id=\"f\" type=\"search\"></label></form></body></html>";

  assert.deepEqual(findings("form-control-label", html), []);
});

// Proves a missing labelledby id on a page with a script is a review, not a failure, because a template may fill it in.
test("MissingLabelledByIdWithScript_IsNeedsReview", () => {
  const html = "<html lang=\"en\"><head><title>T</title></head><body><script></script>"
    + "<map name=\"m\"><area id=\"t\" shape=\"rect\" coords=\"0,0,1,1\" href=\"/a\" aria-labelledby=\"gone\">"
    + "</map></body></html>";

  const found = findings("area-alt", html);

  assert.equal(found.length, 1);
  assert.equal(found[0].status, A11yStatus.NeedsReview);
});

// Proves a focusable link inside an aria-hidden subtree is reported, because focus disappears for a screen reader user.
test("AriaHiddenFocusable_FocusableInsideAriaHidden_Fails", () => {
  const html = "<html lang=\"en\"><head><title>T</title></head><body>"
    + "<div aria-hidden=\"true\"><a href=\"/help\">Help</a></div></body></html>";

  assert.equal(findings("aria-hidden-focusable", html).length, 1);
  assert.equal(findings("aria-hidden-focusable", html)[0].status, A11yStatus.Failed);
});

// Proves a link taken out of the tab order inside an aria-hidden subtree passes, because no one can reach it.
test("AriaHiddenFocusable_TabindexMinusOne_Passes", () => {
  const html = "<html lang=\"en\"><head><title>T</title></head><body>"
    + "<div aria-hidden=\"true\"><a href=\"/help\" tabindex=\"-1\">Help</a></div></body></html>";

  assert.deepEqual(findings("aria-hidden-focusable", html), []);
});

// Proves en-US and en pass the BCP 47 check while English and en_US fail it, so a real tag is told from a made-up one.
test("HtmlLangValidRule_Bcp47", () => {
  const cases = [["en-US", true], ["en", true], ["English", false], ["en_US", false]];

  for (const [value, passes] of cases) {
    const html = `<html lang="${value}"><head><title>T</title></head><body><p>Text</p></body></html>`;
    assert.equal(findings("html-lang-valid", html).length === 0, passes, `The lang value '${value}' was judged wrong.`);
  }
});

// Proves the HTML autofill sequence for a shipping street address passes while a made-up name fails.
test("AutocompleteValidRule_TokenSequence", () => {
  const cases = [
    ["shipping street-address", true],
    ["username", true],
    ["on", true],
    ["home tel", true],
    ["home street-address", false],
    ["foo", false],
    ["shipping foo", false],
  ];

  for (const [value, passes] of cases) {
    const html = "<html lang=\"en\"><head><title>T</title></head><body><form>"
      + `<label for="f">Field</label><input id="f" name="f" type="text" autocomplete="${value}">`
      + "</form></body></html>";
    assert.equal(findings("autocomplete-valid", html).length === 0, passes, `The autocomplete value '${value}' was judged wrong.`);
  }
});

// Proves a button whose name does not hold its visible words fails the label-in-name rule.
test("LabelContentNameMismatch_VisibleTextNotInLabel_Fails", () => {
  const html = "<html lang=\"en\"><head><title>T</title></head><body>"
    + "<button aria-label=\"Find it\">Search</button></body></html>";

  assert.equal(findings("label-content-name-mismatch", html).length, 1);
  assert.equal(findings("label-content-name-mismatch", html)[0].status, A11yStatus.Failed);
});

// Proves a name that starts with the visible words passes, so a longer label is allowed.
test("LabelContentNameMismatch_NameHoldsVisibleText_Passes", () => {
  const html = "<html lang=\"en\"><head><title>T</title></head><body>"
    + "<button aria-label=\"Search the site\">Search</button></body></html>";

  assert.deepEqual(findings("label-content-name-mismatch", html), []);
});

// Proves an invented aria- attribute fails and a real one passes, so a typo cannot reach a screen reader.
test("AriaValidAttr_UnknownAttribute_Fails", () => {
  assert.equal(findings(
    "aria-valid-attr",
    "<html lang=\"en\"><head><title>T</title></head><body><div aria-labl=\"x\">x</div></body></html>").length, 1);
  assert.deepEqual(findings(
    "aria-valid-attr",
    "<html lang=\"en\"><head><title>T</title></head><body><div aria-label=\"x\">x</div></body></html>"), []);
});

// Proves a value outside the WAI-ARIA type fails and a listed token passes.
test("AriaValidAttrValue_BadToken_Fails", () => {
  assert.equal(findings(
    "aria-valid-attr-value",
    "<html lang=\"en\"><head><title>T</title></head><body><button aria-expanded=\"maybe\">M</button></body></html>").length, 1);
  assert.deepEqual(findings(
    "aria-valid-attr-value",
    "<html lang=\"en\"><head><title>T</title></head><body><button aria-expanded=\"false\">M</button></body></html>"), []);
});

// Proves an id reference to an id that is not on the page fails, so a broken relation is caught.
test("AriaValidAttrValue_MissingIdReference_Fails", () => {
  const html = "<html lang=\"en\"><head><title>T</title></head><body><button aria-describedby=\"gone\">M</button></body></html>";

  assert.equal(findings("aria-valid-attr-value", html).length, 1);
});

// Proves a role that misses its required attribute fails, and a native checkbox is exempt.
test("AriaRequiredAttr_MissingAriaChecked_Fails", () => {
  assert.equal(findings(
    "aria-required-attr",
    "<html lang=\"en\"><head><title>T</title></head><body><div role=\"checkbox\">I agree</div></body></html>").length, 1);
  assert.deepEqual(findings(
    "aria-required-attr",
    "<html lang=\"en\"><head><title>T</title></head><body>"
      + "<input type=\"checkbox\" role=\"checkbox\"></body></html>"), []);
});

// Proves a role ARIA in HTML forbids fails and one it allows passes.
test("AriaAllowedRole_ForeignRole_Fails", () => {
  assert.equal(findings(
    "aria-allowed-role",
    "<html lang=\"en\"><head><title>T</title></head><body><h1 role=\"main\">T</h1></body></html>").length, 1);
  assert.deepEqual(findings(
    "aria-allowed-role",
    "<html lang=\"en\"><head><title>T</title></head><body><nav role=\"navigation\"><a href=\"/\">H</a></nav></body></html>"), []);
});

// Proves an area with alt passes and one without a name fails, so an image map says where each part goes.
test("AreaAltRule_NoAlt_Fails", () => {
  assert.equal(findings(
    "area-alt",
    "<html lang=\"en\"><head><title>T</title></head><body><map name=\"m\">"
      + "<area shape=\"rect\" coords=\"0,0,1,1\" href=\"/a\"></map></body></html>").length, 1);
  assert.deepEqual(findings(
    "area-alt",
    "<html lang=\"en\"><head><title>T</title></head><body><map name=\"m\">"
      + "<area shape=\"rect\" coords=\"0,0,1,1\" href=\"/a\" alt=\"Give\"></map></body></html>"), []);
});

// Proves an object with no name and no text fails, and one with a title passes.
test("ObjectAltRule_NoName_Fails", () => {
  assert.equal(findings(
    "object-alt",
    "<html lang=\"en\"><head><title>T</title></head><body><object data=\"/p.pdf\"></object></body></html>").length, 1);
  assert.deepEqual(findings(
    "object-alt",
    "<html lang=\"en\"><head><title>T</title></head><body><object data=\"/p.pdf\" title=\"Plan\"></object></body></html>"), []);
});

// Proves an anchor with no address and no text fails, and one with an id passes.
test("EmptyLinkRule_BareAnchor_Fails", () => {
  assert.equal(findings(
    "empty-link",
    "<html lang=\"en\"><head><title>T</title></head><body><a></a></body></html>").length, 1);
  assert.deepEqual(findings(
    "empty-link",
    "<html lang=\"en\"><head><title>T</title></head><body><a id=\"top\"></a></body></html>"), []);
});

// Proves two runs over the same bytes give the same findings in the same order, so a report never drifts.
test("SameHtmlTwice_SameOrderedFindings", () => {
  const html = "<html><head></head><body><img src=\"/a.png\"><a href=\"/x\"></a>"
    + "<input type=\"text\"><div role=\"checkbox\">x</div></body></html>";
  const context = { pageUrl: PAGE_URL, truncated: false };

  const first = evaluatePage(html, context);
  const second = evaluatePage(html, context);

  assert.equal(first.length, second.length);
  for (let i = 0; i < first.length; i++) {
    assert.equal(first[i].ruleId, second[i].ruleId);
    assert.equal(first[i].path, second[i].path);
    assert.equal(first[i].line, second[i].line);
  }
});

// Proves a whitespace-only alt counts as missing, so a blank alt cannot pass as decoration.
test("ImgAltRule_WhitespaceAlt_Fails", () => {
  const html = "<html lang=\"en\"><head><title>T</title></head><body><img src=\"/a.png\" alt=\"   \"></body></html>";

  const found = findings("img-alt", html);

  assert.equal(found.length, 1);
  assert.equal(found[0].status, A11yStatus.Failed);
});

// Proves an image with role="presentation" or role="none" is skipped in any case, so a decorative role needs no alt.
test("ImgAltRule_PresentationRoleWithoutAlt_Passes", () => {
  const presentation = "<html lang=\"en\"><head><title>T</title></head><body><img src=\"/a.png\" role=\"Presentation\"></body></html>";
  const none = "<html lang=\"en\"><head><title>T</title></head><body><img src=\"/a.png\" role=\"NONE\"></body></html>";

  assert.deepEqual(findings("img-alt", presentation), []);
  assert.deepEqual(findings("img-alt", none), []);
});
