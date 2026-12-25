// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import test from "node:test";
import { fileURLToPath } from "node:url";
import {
  auditPages,
  baselineFromSite,
  crawlSite,
  createGuardedFetch,
  evaluateGate,
  isBlockedAddress,
  normalizeUrl,
  parseBaseline,
  toHtml,
  toJson,
  toMarkdown,
  toText,
} from "../src/index.js";

const CLI = fileURLToPath(new URL("../cli.js", import.meta.url));

const SITE = auditPages("https://example.com/", [
  { url: "https://example.com/", html: "<html lang=\"en\"><head><title>a</title></head><body><main><h1>a</h1><img src=\"x.png\"></main></body></html>" },
  { url: "https://example.com/about", html: "<html lang=\"en\"><head><title>b</title></head><body><main><h1>b</h1><a href=\"/a\">A</a></main></body></html>" },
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

/** Craws example.com once and asserts its audited page pathnames are exactly the expected ones, in order; returns the outcome. */
async function assertCrawledPathnames(fetcher, ...expected) {
  const outcome = await crawlSite("https://example.com/", { fetcher });
  assert.deepEqual(outcome.pages.map((entry) => new URL(entry.url).pathname), expected);
  return outcome;
}

// Proves the host guard refuses loopback and private addresses.
test("the host guard blocks internal addresses", () => {
  for (const host of ["localhost", "api.localhost", "127.0.0.1", "10.1.2.3", "192.168.1.4", "::1", "fd00::1"]) {
    assert.equal(isBlockedAddress(host), true, host);
  }
  assert.equal(isBlockedAddress("example.com"), false);
  assert.equal(isBlockedAddress("8.8.8.8"), false);
});

// Proves the host guard's IPv4 and IPv6 ranges block exactly their boundaries and pass the next address, and that
// brackets are stripped.
test("the host guard checks address boundaries", () => {
  for (const host of ["[::1]", "0.0.0.0", "169.254.1.1", "172.16.0.1", "172.31.255.255", "100.64.0.1", "100.127.255.255", "fd00::1", "fe80::1", "::"]) {
    assert.equal(isBlockedAddress(host), true, host);
  }
  for (const host of ["172.32.0.1", "100.128.0.1", "999.1.1.1", "2001:db8::1", "localhost.example.com"]) {
    assert.equal(isBlockedAddress(host), false, host);
  }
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

  await assertCrawledPathnames(site.fetcher, "/", "/b", "/c");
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

  const outcome = await assertCrawledPathnames(site.fetcher, "/", "/public");
  assert.equal(outcome.pagesSkippedByRobots, 1);
});

// Proves the default transport reads through the guarded fetcher of anointed-seo: a page comes back as a typed result with
// its status, type and body, and no request leaves the machine.
test("the guarded fetch of anointed-seo reads one page", async () => {
  const fetchOne = createGuardedFetch({
    fetchImpl: async () => new Response("<html lang=\"en\"></html>", { status: 200, headers: { "content-type": "text/html" } }),
    resolveHost: async () => ["93.184.216.34"],
  });

  const answer = await fetchOne("https://example.com/");

  assert.equal(answer.statusCode, 200);
  assert.equal(answer.finalUrl, "https://example.com/");
  assert.equal(answer.contentType, "text/html");
  assert.equal(answer.body, "<html lang=\"en\"></html>");
  assert.equal(answer.failure, null);
});

// Proves this kit keeps its same-host rule over the guarded fetcher: an off-host redirect is a typed failure and no
// request ever goes to the other host, because the Location is checked before the one hop.
test("the guarded fetch refuses a redirect off the host", async () => {
  const requested = [];
  const fetchOne = createGuardedFetch({
    fetchImpl: async (url) => {
      requested.push(url);
      return new Response(null, { status: 301, headers: { location: "https://other.example/" } });
    },
    resolveHost: async () => ["93.184.216.34"],
  });

  const answer = await fetchOne("https://example.com/old");

  assert.equal(answer.statusCode, null);
  assert.match(answer.failure, /leaves example\.com for other\.example/);
  assert.deepEqual(requested, ["https://example.com/old"]);
});

// Proves a redirect to a loopback or private host is a typed failure against the original URL: the crawler returns the
// failure instead of crashing in bodyResult, and never reads the refused target.
test("the guarded fetch returns a failed redirect to a blocked host", async () => {
  const requested = [];
  const read = async (url) => {
    requested.push(url);
    if (new URL(url).pathname === "/old") {
      return { statusCode: 301, contentType: "text/html", body: Buffer.alloc(0), location: "http://127.0.0.1/target" };
    }
    return { statusCode: 200, contentType: "text/html", body: Buffer.from("<html></html>"), location: null };
  };
  const fetchOne = createGuardedFetch({ read, timeoutMs: 1000 });

  const answer = await fetchOne("https://example.com/old");

  assert.equal(answer.statusCode, null);
  assert.match(answer.failure, /loopback or private/);
  assert.deepEqual(requested, ["https://example.com/old"]);
});

// Proves a redirect target that cannot be read is a typed failure against the original URL instead of a crash: the fetch
// returns the redirect target's failure rather than reading answer.body of a missing answer.
test("the guarded fetch returns a failed redirect target instead of crashing", async () => {
  const read = async (url) => {
    if (new URL(url).pathname === "/target") {
      throw new Error("ECONNREFUSED");
    }
    return { statusCode: 301, contentType: "text/html", body: Buffer.alloc(0), location: "/target" };
  };
  const fetchOne = createGuardedFetch({ read, timeoutMs: 1000 });

  const answer = await fetchOne("https://example.com/old");

  assert.equal(answer.statusCode, null);
  assert.equal(answer.url, "https://example.com/old");
  assert.match(answer.failure, /redirect target failed/);
});

// Proves the crawler resets which agent group applies between user-agent blocks: a later group for another agent cannot
// leak its disallow rules onto this crawler once its own group has ended.
test("the crawl resets robots rules between agent groups", async () => {
  const site = fakeSite({
    "/": { body: `<html lang="en"><head><title>home</title></head><body><main><a href="/private">P</a><a href="/public">U</a></main></body></html>` },
    "/robots.txt": { body: "User-agent: anointed-a11y-audit\nDisallow: /private\n\nUser-agent: Googlebot\nDisallow: /\n", contentType: "text/plain" },
    "/private": { body: page("private") },
    "/public": { body: page("public") },
  });

  const outcome = await crawlSite("https://example.com/", { fetcher: site.fetcher });

  assert.deepEqual(outcome.pages.map((entry) => new URL(entry.url).pathname), ["/", "/public"]);
  assert.equal(outcome.pagesSkippedByRobots, 1);
});

// Proves the sitemap goes through the crawl planner of anointed-seo: same-origin pages only, once each, in sitemap order.
test("the crawl plans the sitemap through anointed-seo", async () => {
  const site = fakeSite({
    "/sitemap.xml": {
      contentType: "application/xml",
      body: "<urlset><url><loc>https://example.com/</loc></url><url><loc>https://example.com/b</loc></url>"
        + "<url><loc>https://example.com/b</loc></url><url><loc>https://other.example/c</loc></url></urlset>",
    },
    "/": { body: page("a") },
    "/b": { body: page("b") },
  });

  const outcome = await crawlSite("https://example.com/", { fetcher: site.fetcher, delayMs: 0 });

  assert.deepEqual(site.requested, ["/sitemap.xml", "/robots.txt", "/", "/b"]);
  assert.equal(outcome.pages.length, 2);
  assert.equal(outcome.pagesSkippedByCap, 0);
});

// Proves the crawl waits delayMs before every page after the first and not before it, so a crawl is polite by default.
test("crawlSite waits delayMs between pages, not before the first", async () => {
  const site = fakeSite({
    "/": { body: `<html lang="en"><head><title>home</title></head><body><main><a href="/b">B</a><a href="/c">C</a></main></body></html>` },
    "/b": { body: page("b") },
    "/c": { body: page("c") },
  });
  const waits = [];

  const outcome = await crawlSite("https://example.com/", {
    fetcher: site.fetcher,
    useSitemap: false,
    respectRobots: false,
    delayMs: 250,
    sleep: async (ms) => {
      waits.push(ms);
    },
  });

  assert.deepEqual(waits, [250, 250]);
  assert.equal(outcome.pages.length, 3);
});

// Proves a delay outside 0 to 600000 is refused with a RangeError, so a typo cannot pause a crawl for hours.
test("crawlSite rejects a delay outside 0..600000", async () => {
  for (const delayMs of [-1, 600001, 2.5]) {
    await assert.rejects(
      () => crawlSite("https://example.com/", { fetcher: fakeSite({}).fetcher, delayMs }),
      RangeError,
      String(delayMs),
    );
  }
});

// Proves the CLI reads --delay-ms, names the pacing it used, and refuses a value outside the range with exit code 2.
test("cli accepts --delay-ms and rejects a negative value", () => {
  const paced = spawnSync(process.execPath, [CLI, "http://127.0.0.1/", "--delay-ms", "250"], { encoding: "utf8", timeout: 60000 });
  assert.match(paced.stderr, /250 ms delay between pages/);

  const silent = spawnSync(process.execPath, [CLI, "http://127.0.0.1/", "--delay-ms", "0"], { encoding: "utf8", timeout: 60000 });
  assert.match(silent.stderr, /no delay between requests/);

  const negative = spawnSync(process.execPath, [CLI, "http://127.0.0.1/", "--delay-ms", "-1"], { encoding: "utf8", timeout: 60000 });
  assert.equal(negative.status, 2, negative.stderr);
  assert.match(negative.stderr, /--delay-ms needs a whole number/);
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

// Proves a run that read no page fails the gate, so a site the audit could not reach is not a clean site.
test("the gate fails when no page was read", () => {
  const unread = { ...SITE, pages: SITE.pages.map((page) => ({ ...page, failure: "The request failed." })), pagesFailed: 2 };

  const gate = evaluateGate(unread, 100, null);

  assert.equal(gate.pagesRead, 0);
  assert.equal(gate.readNothing, true);
  assert.equal(gate.passed, false);
});

// Proves the gate counts the pages a run read, so the summary can say how many pages were audited.
test("the gate counts the pages it read", () => {
  const gate = evaluateGate(SITE, 0, null);

  assert.equal(gate.pagesRead, 2);
  assert.equal(gate.readNothing, false);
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


