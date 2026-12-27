// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import { checkMeta, checkMetaUrl, MetaChecker, MetaHead, metaReportToJson } from "../src/meta.js";

function document(head) {
  return `<!doctype html><html lang="en"><head>${head}</head><body></body></html>`;
}

function codes(report) {
  return report.findings.map((finding) => finding.code);
}

test("a missing title is an error", () => {
  const report = new MetaChecker().check(
    document('<meta name="description" content="A description long enough to pass the minimum length check in this test case." />'),
  );

  assert.equal(report.passed, false);
  assert.equal(report.errorCount, 1);
  assert.ok(codes(report).includes("meta.title.missing"));
});

test("title branches are mutually exclusive", () => {
  const missing = new MetaChecker().check(
    document('<meta name="description" content="A description long enough to pass the minimum length check in this test case." />'),
  );
  assert.ok(codes(missing).includes("meta.title.missing"));
  assert.ok(!codes(missing).includes("meta.title.long"));
  assert.ok(!codes(missing).includes("meta.title.short"));

  const long = new MetaChecker().check(document(`<title>${"a".repeat(80)}</title>`));
  assert.ok(codes(long).includes("meta.title.long"));
  assert.ok(!codes(long).includes("meta.title.short"));

  const short = new MetaChecker().check(document("<title>Hi</title>"));
  assert.ok(codes(short).includes("meta.title.short"));
  assert.ok(!codes(short).includes("meta.title.long"));
});

test("description branches are mutually exclusive", () => {
  const missing = new MetaChecker().check(document("<title>A page title that is long enough</title>"));
  assert.ok(codes(missing).includes("meta.description.missing"));
  assert.ok(!codes(missing).includes("meta.description.long"));
  assert.ok(!codes(missing).includes("meta.description.short"));

  const long = new MetaChecker().check(
    document(`<title>A page title that is long enough</title><meta name="description" content="${"a".repeat(200)}" />`),
  );
  assert.ok(codes(long).includes("meta.description.long"));
  assert.ok(!codes(long).includes("meta.description.short"));

  const short = new MetaChecker().check(
    document('<title>A page title that is long enough</title><meta name="description" content="Short." />'),
  );
  assert.ok(codes(short).includes("meta.description.short"));
  assert.ok(!codes(short).includes("meta.description.long"));
});

test("long and short titles warn", () => {
  const long = new MetaChecker().check(document(`<title>${"a".repeat(80)}</title>`));
  const short = new MetaChecker().check(document("<title>Hi</title>"));

  assert.ok(codes(long).includes("meta.title.long"));
  assert.ok(codes(short).includes("meta.title.short"));
});

test("conflicting canonicals are an error", () => {
  const head = '<title>A page title that is long enough</title>'
    + '<link rel="canonical" href="https://example.com/a" />'
    + '<link rel="canonical" href="https://example.com/b" />';
  const report = new MetaChecker().check(document(head), "https://example.com/a");

  assert.ok(codes(report).includes("meta.canonical.conflict"));
  assert.equal(report.passed, false);
});

test("a relative canonical warns and a missing canonical warns", () => {
  const relative = new MetaChecker().check(
    document('<title>A page title that is long enough</title><link rel="canonical" href="/a" />'),
    "https://example.com/a",
  );
  const missing = new MetaChecker().check(document("<title>A page title that is long enough</title>"));

  assert.ok(codes(relative).includes("meta.canonical.relative"));
  assert.ok(codes(missing).includes("meta.canonical.missing"));
});

test("incomplete open graph warns", () => {
  const report = new MetaChecker().check(
    document('<title>A page title that is long enough</title><meta property="og:title" content="Only the title" />'),
  );

  assert.ok(codes(report).includes("meta.og.incomplete"));
});

test("noindex is reported without failing the page", () => {
  const report = new MetaChecker().check(
    document('<title>A page title that is long enough</title><meta name="robots" content="noindex, nofollow" />'),
  );

  assert.ok(codes(report).includes("meta.robots.noindex"));
  assert.ok(codes(report).includes("meta.robots.nofollow"));
});

test("the head parser decodes entities", () => {
  const head = "<title>A &amp; B page title that is long enough</title>"
    + '<meta name="description" content="Fish &amp; chips, described at a length that clears the minimum threshold used here." />'
    + '<meta property="og:title" content="A &amp; B" />'
    + '<meta name="twitter:card" content="summary_large_image" />';
  const parsed = MetaHead.parse(document(head));

  assert.equal(parsed.title, "A & B page title that is long enough");
  assert.ok(parsed.description.startsWith("Fish & chips"));
  assert.equal(parsed.openGraph("og:title"), "A & B");
  assert.equal(parsed.twitter("card"), "summary_large_image");
  assert.equal(parsed.lang, "en");
});

test("duplicate titles across pages are reported", () => {
  const head = '<title>The very same page title for every page</title><link rel="canonical" href="https://example.com/a" />';
  const other = head.replace("https://example.com/a", "https://example.com/b");
  const report = new MetaChecker().checkPages([
    { url: "https://example.com/a", html: document(head) },
    { url: "https://example.com/b", html: document(other) },
  ]);

  assert.equal(codes(report).filter((code) => code === "meta.title.duplicate").length, 2);
});

test("hreflang reciprocity is checked across pages", () => {
  const english = "<title>An English page title that is long enough</title>"
    + '<link rel="alternate" hreflang="en" href="https://example.com/en" />'
    + '<link rel="alternate" hreflang="fr" href="https://example.com/fr" />';
  const french = "<title>Une page francaise avec un titre assez long</title>"
    + '<link rel="alternate" hreflang="fr" href="https://example.com/fr" />'
    + '<link rel="alternate" hreflang="de" href="https://example.com/de" />';
  const report = new MetaChecker().checkPages([
    { url: "https://example.com/en", html: document(english) },
    { url: "https://example.com/fr", html: document(french) },
  ]);

  assert.ok(report.findings.some(
    (finding) => finding.code === "meta.hreflang.not-reciprocal" && finding.page === "https://example.com/en",
  ));
});

test("a clean page passes with a perfect score", () => {
  const title = "A complete product page for testing";
  const description = "This page describes the product in enough detail for a search snippet to be useful.";
  const head = `<title>${title}</title>`
    + `<meta name="description" content="${description}" />`
    + '<link rel="canonical" href="https://example.com/clean" />'
    + '<link rel="alternate" hreflang="en" href="https://example.com/clean" />'
    + `<meta property="og:title" content="${title}" />`
    + `<meta property="og:description" content="${description}" />`
    + '<meta property="og:image" content="https://example.com/clean.png" />'
    + '<meta name="twitter:card" content="summary_large_image" />';
  const report = new MetaChecker().check(document(head), "https://example.com/clean");

  assert.deepEqual(report.findings.map(String), []);
  assert.equal(report.passed, true);
  assert.equal(report.score, 100);
});

test("the JSON report carries codes and severity", () => {
  const json = metaReportToJson(new MetaChecker().check(document("")));

  assert.ok(json.includes('"code":"meta.title.missing"'));
  assert.ok(json.includes('"severity":"error"'));
  assert.ok(json.includes('"passed":false'));
});

test("checkMetaUrl reports the HTTP status and X-Robots-Tag", async () => {
  const fetchImpl = async () => ({
    ok: false,
    status: 404,
    statusText: "Not Found",
    headers: { get: (name) => (name.toLowerCase() === "x-robots-tag" ? "noindex, nofollow" : null) },
    text: async () => document(""),
  });

  const report = await checkMetaUrl("https://example.com/missing", fetchImpl);

  assert.ok(codes(report).includes("meta.http.status"));
  assert.ok(codes(report).includes("meta.xrobots.noindex"));
  assert.ok(codes(report).includes("meta.xrobots.nofollow"));
});

test("duplicate descriptions, short descriptions and a missing Twitter card are reported", () => {
  const shared = "A description shared by two pages that is long enough to be useful in a search result.";
  const pages = [
    { url: "https://example.com/one", html: document(`<title>A page title that is long enough</title><meta name="description" content="${shared}" />`) },
    { url: "https://example.com/two", html: document(`<title>Another page title that is long enough</title><meta name="description" content="${shared}" />`) },
  ];

  const report = new MetaChecker().checkPages(pages);
  const shortReport = new MetaChecker().check(
    document('<title>A page title that is long enough</title><meta name="description" content="Too short." />'),
    "https://example.com/one",
  );

  assert.ok(codes(report).includes("meta.description.duplicate"));
  assert.ok(codes(shortReport).includes("meta.description.short"));
  assert.ok(codes(shortReport).includes("meta.twitter.missing"));
});

test("an invalid hreflang is reported", () => {
  const report = new MetaChecker().check(
    document('<title>A page title that is long enough</title><link rel="alternate" hreflang="english" href="https://example.com/en" />'),
    "https://example.com/en",
  );

  assert.ok(codes(report).includes("meta.hreflang.invalid"));
});

/**
 * Proves the issue's page is caught: two description tags with different text are one warning-severity
 * `meta.description.multiple` finding, not silence, and the cross-page `meta.description.duplicate` code is not used
 * for a problem inside a single page.
 */
test("two conflicting description tags on one page are reported", () => {
  const head = '<title>A decent page title that is long enough ok</title>'
    + '<meta name="description" content="First description of the page that is long enough to pass the minimum length check easily here." />'
    + '<meta name="description" content="Second conflicting description of the page that is also long enough to pass the length check." />';
  const report = new MetaChecker().check(document(head), "https://example.com/");
  const finding = report.findings.find((item) => item.code === "meta.description.multiple");

  assert.ok(finding);
  assert.equal(finding.severity, "warning");
  assert.ok(!codes(report).includes("meta.description.duplicate"));
});

/**
 * Proves every single-value tag is counted: a second <title>, og:title, og:description, og:image and twitter:card each
 * produce their own code, so a page that declares two of each is reported for all of them.
 */
test("duplicate title, og and twitter card tags are each reported", () => {
  const head = '<title>First page title that is long enough</title>'
    + '<title>Second page title that is long enough</title>'
    + '<meta property="og:title" content="First share title" />'
    + '<meta property="og:title" content="Second share title" />'
    + '<meta property="og:description" content="First share description." />'
    + '<meta property="og:description" content="Second share description." />'
    + '<meta property="og:image" content="https://example.com/one.png" />'
    + '<meta property="og:image" content="https://example.com/two.png" />'
    + '<meta name="twitter:card" content="summary" />'
    + '<meta name="twitter:card" content="summary_large_image" />';
  const report = new MetaChecker().check(document(head), "https://example.com/");

  for (const code of ["meta.title.multiple", "meta.og.title.multiple", "meta.og.description.multiple", "meta.og.image.multiple", "meta.twitter.card.multiple"]) {
    assert.ok(codes(report).includes(code), `${code} should be reported`);
  }
});

/**
 * Proves the check counts tags rather than comparing text: two identical og:image tags are still a warning, and the
 * message says the content is the same so a caller knows the fix is only to remove the duplicate.
 */
test("identical duplicate tags are still reported", () => {
  const head = '<title>A page title that is long enough</title>'
    + '<meta property="og:image" content="https://example.com/same.png" />'
    + '<meta property="og:image" content="https://example.com/same.png" />';
  const report = new MetaChecker().check(document(head), "https://example.com/");
  const finding = report.findings.find((item) => item.code === "meta.og.image.multiple");

  assert.ok(finding);
  assert.ok(finding.message.includes("same content"));
  assert.equal(finding.severity, "warning");
});

/**
 * Proves a head with one of each tag raises no duplicate finding, so the new check does not add noise to a correct page.
 */
test("a page with one of each tag reports no duplicate finding", () => {
  const head = '<title>A page title that is long enough</title>'
    + '<meta name="description" content="A description long enough to pass the minimum length check in this test case." />'
    + '<meta property="og:title" content="A share title" />'
    + '<meta property="og:image" content="https://example.com/one.png" />'
    + '<meta name="twitter:card" content="summary_large_image" />';
  const report = new MetaChecker().check(document(head), "https://example.com/");

  assert.ok(!codes(report).some((code) => code.endsWith(".multiple")));
});

/**
 * Proves the issue's page: a root canonical written without the trailing slash names the same URL as the page
 * with it, so no `meta.canonical.other` finding is raised.
 */
test("a root canonical without the trailing slash matches the page", () => {
  const head = '<title>A decent page title that is long enough ok</title>'
    + '<link rel="canonical" href="https://example.com">';
  const report = checkMeta(document(head), "https://example.com/");

  assert.ok(!codes(report).includes("meta.canonical.other"));
});

/**
 * Proves the issue's exact repro, which passes the page as a {url} descriptor, compares the canonical against
 * that URL instead of treating the descriptor itself as the page address.
 */
test("a page given as a {url} descriptor is compared by its URL", () => {
  const head = '<title>A decent page title that is long enough ok</title>'
    + '<link rel="canonical" href="https://example.com">';
  const report = checkMeta(document(head), { url: "https://example.com/" });

  assert.ok(!codes(report).includes("meta.canonical.other"));
});

/**
 * Proves the root-slash tolerance does not hide a real mismatch: a canonical naming another page is still
 * reported as `meta.canonical.other`.
 */
test("a canonical on another page is still reported", () => {
  const head = '<title>A decent page title that is long enough ok</title>'
    + '<link rel="canonical" href="https://example.com/elsewhere">';
  const report = checkMeta(document(head), { url: "https://example.com/" });

  assert.ok(codes(report).includes("meta.canonical.other"));
});

/**
 * Proves the meta tag reader treats an empty description content as missing rather than short, so an empty value is
 * not reported with the wrong code or length.
 */
test("treats an empty description as missing", () => {
  const report = new MetaChecker().check(
    document('<title>A page title that is long enough</title><meta name="description" content="" />'),
  );

  assert.ok(codes(report).includes("meta.description.missing"));
  assert.ok(!codes(report).includes("meta.description.short"));
});

/**
 * Proves the link reader accepts a rel attribute that lists several tokens, taking the canonical from
 * `rel="canonical alternate"` instead of requiring the token to be the whole value.
 */
test("reads a canonical from a link whose rel lists several tokens", () => {
  const head = MetaHead.parse('<link rel="canonical alternate" href="https://example.com/x">');

  assert.deepEqual(head.canonicals, ["https://example.com/x"]);
});

/**
 * Proves the link reader skips an alternate whose hreflang is empty, so a blank language tag never becomes a
 * hreflang link that would fail reciprocity checks later.
 */
test("skips alternates with an empty hreflang", () => {
  const head = MetaHead.parse('<link rel="alternate" hreflang="" href="https://example.com/e">');

  assert.equal(head.alternates.length, 0);
});
