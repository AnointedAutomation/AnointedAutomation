// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import {
  Donor,
  FixedClock,
  Gift,
  GiftKind,
  InMemoryReceiptNumbering,
  NonCashCategory,
  Organization,
  PassThroughHtmlRenderer,
  PostalAddress,
  ReceiptBuilder,
  StatementTexts,
  TemplateSections,
  TokenReplacer,
  HtmlReceiptTemplate,
  escapeHtml,
} from "../src/index.js";

function address() {
  return new PostalAddress({ line1: "1 Example Way", line2: null, city: "Exampleville", region: "EX", postalCode: "00000", countryCode: "US" });
}

function organization(legalName = "Example Community Fellowship") {
  return new Organization({ legalName, ein: "00-0000000", address: address(), isReligiousOrg: false, signerName: "Pat Example", signerTitle: "Treasurer" });
}

function donor(displayName = "Pat Example") {
  return new Donor({ id: "donor-1", displayName, familyName: "Example", address: address(), emails: [], householdId: null });
}

function receipt(displayName) {
  return ReceiptBuilder.build(organization(), donor(displayName), new Gift({
    id: "gift-1",
    donorId: "donor-1",
    date: "2026-12-01",
    kind: GiftKind.Cash,
    amountMinor: 25000,
    currency: "USD",
    description: null,
    nonCashCategory: NonCashCategory.None,
    fundOrNote: null,
    benefits: [],
  }), {
    texts: StatementTexts.Pub1771,
    clock: new FixedClock({ today: "2027-01-15" }),
    numbering: new InMemoryReceiptNumbering({ prefix: "R-", start: 1 }),
    donorFilingDeadline: null,
  });
}

function template(sections = TemplateSections.Default) {
  return new HtmlReceiptTemplate({ sections, language: "en" });
}

/**
 * Proves a donor name that carries markup and a script tag cannot inject one.
 */
test("a script in the donor name is encoded", () => {
  const html = template().renderHtml(receipt("<script>alert(1)</script> & Co"));

  assert.match(html, /&lt;script&gt;/);
  assert.match(html, /&amp; Co/);
  assert.doesNotMatch(html, /<script>/);
});

/**
 * Proves a token value that carries markup is encoded before it reaches the header.
 */
test("a header token value with markup is encoded", () => {
  const html = template().renderHtml(receipt("Pat Example"));
  const markedHtml = template().renderHtml(ReceiptBuilder.build(organization("Example & <Charity>"), donor(), new Gift({
    id: "gift-1", donorId: "donor-1", date: "2026-12-01", kind: GiftKind.Cash, amountMinor: 25000, currency: "USD",
    description: null, nonCashCategory: NonCashCategory.None, fundOrNote: null, benefits: [],
  }), {
    texts: StatementTexts.Pub1771,
    clock: new FixedClock({ today: "2027-01-15" }),
    numbering: new InMemoryReceiptNumbering({ prefix: "R-", start: 1 }),
    donorFilingDeadline: null,
  }));

  assert.match(html, /<h1>Example Community Fellowship<\/h1>/);
  assert.match(markedHtml, /<h1>Example &amp; &lt;Charity&gt;<\/h1>/);
  assert.doesNotMatch(markedHtml, /<Charity>/);
});

/**
 * Proves an unknown token is an error that names the token, not a silent blank.
 */
test("an unknown token throws", () => {
  const sections = new TemplateSections({ header: "<h1>{unknownToken}</h1>\n", footer: "{organizationEin}\n" });

  assert.throws(() => template(sections).renderHtml(receipt("Pat Example")), /Unknown template token \{unknownToken\}\./);
});

/**
 * Proves every rendered document points at nothing outside itself.
 */
test("the html has no external references", () => {
  const html = template().renderHtml(receipt("Pat Example"));

  // "://" catches every scheme, so the test names no endpoint of its own.
  for (const forbidden of ["://", "<script", "<link", "<img", "url("]) {
    assert.ok(!html.includes(forbidden), `the html carries ${forbidden}`);
  }
  assert.match(html, /@media print/);
  assert.equal([...html.matchAll(/<style>/g)].length, 1);
});

/**
 * Proves the pass-through renderer returns the HTML as UTF-8 bytes and nothing else.
 */
test("the pass-through renderer returns utf8 bytes", () => {
  const html = template().renderHtml(receipt("Pat Example"));
  const bytes = PassThroughHtmlRenderer.render(html);

  assert.ok(bytes instanceof Uint8Array);
  assert.deepEqual(bytes, new TextEncoder().encode(html));
});

/**
 * Proves the language is required and must be a code such as en or en-US.
 */
test("the language is validated", () => {
  assert.equal(new HtmlReceiptTemplate({ sections: TemplateSections.Default, language: "en-US" }).language, "en-US");
  assert.throws(() => new HtmlReceiptTemplate({ sections: TemplateSections.Default, language: "" }), TypeError);
  assert.throws(() => new HtmlReceiptTemplate({ sections: TemplateSections.Default, language: "english" }), TypeError);
  assert.throws(() => new HtmlReceiptTemplate({ sections: TemplateSections.Default, language: "EN" }), TypeError);
  assert.throws(() => new HtmlReceiptTemplate({ sections: TemplateSections.Default, language: "en-us" }), TypeError);
  assert.throws(() => new HtmlReceiptTemplate({ sections: null, language: "en" }), TypeError);
  assert.throws(() => new TemplateSections({ header: null, footer: "x" }), TypeError);
});

/**
 * Proves the escaping matches System.Net.WebUtility.HtmlEncode for the five markup characters and for the Latin-1
 * range, which is what the shared fixtures compare.
 */
test("escaping matches the dotnet encoder", () => {
  assert.equal(escapeHtml("&<>\"'"), "&amp;&lt;&gt;&quot;&#39;");
  assert.equal(escapeHtml("José Ñúñez 李雷"), "Jos&#233; &#209;&#250;&#241;ez 李雷");
  assert.equal(escapeHtml(null), "");
});

/**
 * Proves the token replacer substitutes in one pass and leaves an unmatched brace alone.
 */
test("the token replacer substitutes in one pass", () => {
  assert.equal(TokenReplacer.replace("{a}-{b}", { a: "1", b: "2" }), "1-2");
  assert.equal(TokenReplacer.replace("open {a", { a: "1" }), "open {a");
  assert.throws(() => TokenReplacer.replace("{c}", { a: "1" }), TypeError);
});
