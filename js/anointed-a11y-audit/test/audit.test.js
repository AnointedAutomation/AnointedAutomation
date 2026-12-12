// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import {
  A11ySource,
  auditPages,
  baselineFromSite,
  crawlSite,
  createGuardedFetch,
  evaluateGate,
  importAxe,
  isBlockedAddress,
  mergeFindings,
  normalizeUrl,
  parseBaseline,
  resetLogger,
  setLogger,
  toHtml,
  toJson,
  toMarkdown,
  toText,
} from "../src/index.js";

const REPORT = "{\"violations\":[{\"id\":\"color-contrast\",\"impact\":\"serious\",\"help\":\"Elements must meet minimum color contrast ratio thresholds\","
  + "\"nodes\":[{\"html\":\"<p class=\\\"muted\\\">Grey</p>\",\"target\":[\"p.muted\"],\"failureSummary\":\"Fix any of the following:\\n  Contrast 2.1\",\"line\":12,\"column\":3}]}]}";

const SITE = auditPages("https://example.com/", [
  { url: "https://example.com/", html: "<html lang=\"en\"><head><title>a</title></head><body><main><img src=\"x.png\"></main></body></html>" },
  { url: "https://example.com/about", html: "<html lang=\"en\"><head><title>b</title></head><body><main><a href=\"/a\">A</a></main></body></html>" },
]);

/** A fake transport that answers the paths a test registered and records every read. */
function fakeSite(answers) {
  const requested = [];
  const read = async (url) => {
    const uri = new URL(url);
    requested.push(uri.pathname);
    const answer = answers[uri.pathname];
    if (answer === undefined) {
      return { statusCode: 404, contentType: "text/plain", body: Buffer.alloc(0), location: null };
    }
    if (typeof answer.redirect === "string") {
      return { statusCode: 301, contentType: "text/html", body: Buffer.alloc(0), location: answer.redirect };
    }
    return { statusCode: 200, contentType: answer.contentType ?? "text/html", body: Buffer.from(answer.body), location: null };
  };
  return { requested, fetcher: createGuardedFetch({ read, timeoutMs: 2000 }) };
}

/** A page that passes every rule. */
function page(title) {
  return `<html lang="en"><head><title>${title}</title></head><body><main><h1>${title}</h1></main></body></html>`;
}

// Proves a violation node becomes a finding with the axe id, impact, element and source.
test("the axe import reads one violation node", () => {
  const findings = importAxe(REPORT, "https://example.com/");

  assert.equal(findings.length, 1);
  assert.equal(findings[0].ruleId, "color-contrast");
  assert.equal(findings[0].impact, 3);
  assert.equal(findings[0].source, A11ySource.Axe);
  assert.equal(findings[0].path, "p.muted");
  assert.equal(findings[0].line, 12);
  assert.match(findings[0].message, /Fix any of the following/);
});

// Proves one problem both stacks report on the same element becomes one finding with source Both.
test("a merge marks one problem from both stacks", () => {
  const native = importAxe(REPORT, "https://example.com/").map((finding) => ({ ...finding, source: A11ySource.Native }));
  const merged = mergeFindings(native, importAxe(REPORT, "https://example.com/"));

  assert.equal(merged.length, 1);
  assert.equal(merged[0].source, A11ySource.Both);
});

// Proves JSON that is not an axe report is refused with a clear message, instead of reading as a clean audit.
test("JSON without violations is refused", () => {
  assert.throws(() => importAxe("{\"passes\":[]}", "https://example.com/"), /violations/);
});

// Proves the host guard refuses loopback and private addresses.
test("the host guard blocks internal addresses", () => {
  for (const host of ["localhost", "api.localhost", "127.0.0.1", "10.1.2.3", "192.168.1.4", "::1", "fd00::1"]) {
    assert.equal(isBlockedAddress(host), true, host);
  }
  assert.equal(isBlockedAddress("example.com"), false);
  assert.equal(isBlockedAddress("8.8.8.8"), false);
});

// Proves two spellings of one page normalize to one URL, so the crawl fetches it once.
test("a URL normalizes away the fragment and the default port", () => {
  assert.equal(normalizeUrl("HTTPS://Example.com:443/a?b=1#top"), "https://example.com/a?b=1");
});

// Proves the fetcher refuses a loopback target without calling the transport.
test("the fetcher refuses a loopback target", async () => {
  let called = false;
  const fetchOne = createGuardedFetch({
    timeoutMs: 1000,
    read: async () => {
      called = true;
      return { statusCode: 200, contentType: "text/html", body: Buffer.from("x"), location: null };
    },
  });

  const result = await fetchOne("http://127.0.0.1/");

  assert.match(result.failure, /loopback or private/);
  assert.equal(called, false);
});

// Proves the crawl reads same-host pages once, in document order, and never leaves the host.
test("the crawl reads same-host pages in document order", async () => {
  const site = fakeSite({
    "/": { body: `<html lang="en"><head><title>home</title></head><body><main><a href="/b">B</a><a href="/c">C</a><a href="https://other.example/x">X</a></main></body></html>` },
    "/b": { body: page("b") },
    "/c": { body: page("c") },
  });

  const outcome = await crawlSite("https://example.com/", { fetcher: site.fetcher });

  assert.deepEqual(outcome.pages.map((entry) => new URL(entry.url).pathname), ["/", "/b", "/c"]);
});

// Proves the page cap stops the crawl and its count says how many pages it left out.
test("the crawl stops at the page cap", async () => {
  const site = fakeSite({
    "/": { body: `<html lang="en"><head><title>home</title></head><body><main><a href="/b">B</a><a href="/c">C</a><a href="/d">D</a></main></body></html>` },
    "/b": { body: page("b") },
    "/c": { body: page("c") },
    "/d": { body: page("d") },
  });

  const outcome = await crawlSite("https://example.com/", { fetcher: site.fetcher, maxPages: 2 });

  assert.equal(outcome.pages.length, 2);
  assert.equal(outcome.pagesSkippedByCap, 2);
});

// Proves a page robots.txt disallows is not fetched and is counted instead.
test("the crawl obeys robots.txt", async () => {
  const site = fakeSite({
    "/": { body: `<html lang="en"><head><title>home</title></head><body><main><a href="/private">P</a><a href="/public">U</a></main></body></html>` },
    "/robots.txt": { body: "User-agent: *\nDisallow: /private\n", contentType: "text/plain" },
    "/public": { body: page("public") },
  });

  const outcome = await crawlSite("https://example.com/", { fetcher: site.fetcher });

  assert.deepEqual(outcome.pages.map((entry) => new URL(entry.url).pathname), ["/", "/public"]);
  assert.equal(outcome.pagesSkippedByRobots, 1);
});

// Proves the text report names the site, counts the pages and carries the note about the limits of a static check.
test("the text report names the site and the limits", () => {
  const report = toText(SITE);

  assert.match(report, /Accessibility report for https:\/\/example\.com\//);
  assert.match(report, /2 pages checked/);
  assert.match(report, /img-alt/);
  assert.match(report, /Check the site by hand/);
});

// Proves the Markdown report lists the same problems and the same counts as the text report.
test("the Markdown report lists the same problems", () => {
  const report = toMarkdown(SITE);

  assert.match(report, /^# Accessibility report for https:\/\/example\.com\//);
  assert.match(report, /`img-alt`/);
  assert.match(report, /\| Critical \| 1 \|/);
});

// Proves the HTML report is one escaped page that names the problem and its element.
test("the HTML report escapes the finding text", () => {
  const report = toHtml(SITE);

  assert.ok(report.startsWith("<!DOCTYPE html>"));
  assert.match(report, /impact-critical/);
  assert.doesNotMatch(report, /<img src=/);
  assert.match(report, /&lt;img/);
});

// Proves the JSON report carries the counts and the lower-case impact names the .NET report writes.
test("the JSON report carries the counts", () => {
  const report = JSON.parse(toJson(SITE));

  assert.equal(report.siteUrl, "https://example.com/");
  assert.equal(report.pagesAudited, 2);
  assert.equal(report.failedByImpact.critical, 1);
  assert.equal(report.pages[0].findings[0].status, "failed");
  assert.equal(report.pages[0].findings[0].impact, "critical");
});

// Proves a baseline survives a round trip, so a committed baseline file keeps accepting the same problems.
test("a baseline round trips", () => {
  const baseline = baselineFromSite(SITE);
  const reloaded = parseBaseline(baseline.toJson());

  assert.equal(reloaded.count, baseline.count);
  assert.equal(reloaded.contains(SITE.pages[0].findings[0]), true);
});

// Proves the gate fails on a new problem and passes when the baseline accepts it.
test("the gate fails on a new problem and passes with the baseline", () => {
  const without = evaluateGate(SITE, 0, null);
  const withBaseline = evaluateGate(SITE, 0, baselineFromSite(SITE));

  assert.equal(without.passed, false);
  assert.equal(without.newFailed, 1);
  assert.equal(withBaseline.passed, true);
  assert.equal(withBaseline.acceptedByBaseline, 1);
});

// Proves a baseline of another version is refused, so an old file cannot silently accept nothing.
test("a baseline of another version is refused", () => {
  assert.throws(() => parseBaseline("{\"version\": 9, \"findings\": []}"), /version/);
});

// Proves a transport answer without a body fails fast, instead of reading as an empty page that passes every rule.
test("a malformed transport answer fails fast", async () => {
  const fetchOne = createGuardedFetch({
    timeoutMs: 1000,
    read: async () => ({ statusCode: 200, contentType: "text/html", location: null }),
  });

  await assert.rejects(() => fetchOne("https://example.com/"), /malformed answer: body is not a Buffer/);
});

// Proves a page list that is not a list of URLs is refused, instead of reading as no extra pages.
test("a page list that is not a list of URLs is refused", async () => {
  await assert.rejects(() => crawlSite("https://example.com/", { pageUrls: "https://example.com/a" }), /list of URLs/);
});

// Proves a catch writes its log line at Warning with the id of the call before it handles the failure.
test("a catch logs at Warning with the id of the call", () => {
  const lines = [];
  setLogger((level, id) => lines.push([level, id]));
  try {
    assert.throws(() => importAxe("not json", "https://example.com/"), /not valid JSON/);
  } finally {
    resetLogger();
  }

  assert.deepEqual(lines, [["warning", "axe.importAxe"]]);
});
