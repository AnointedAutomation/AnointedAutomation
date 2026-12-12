// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { auditSite, crawlPlanned, toJson } from "../src/index.js";

/** The site every test crawls. */
const SITE = "https://example.com/";

/** A page that passes every rule, with a title that names it. */
function page(title) {
  return `<html lang="en"><head><title>${title}</title></head><body><main><h1>${title}</h1></main></body></html>`;
}

/** A sitemap that names the given URLs, in order. */
function sitemap(urls) {
  return `<?xml version="1.0" encoding="UTF-8"?><urlset>${urls.map((url) => `<url><loc>${url}</loc></url>`).join("")}</urlset>`;
}

/**
 * A fake transport that answers the paths a test registered, records every host and path it was asked for, and counts
 * how many answers are open at once.
 */
function fakeSite(answers) {
  const requested = [];
  let inFlight = 0;
  let maxInFlight = 0;
  const read = async (url) => {
    const uri = new URL(url);
    requested.push(`${uri.host}${uri.pathname}`);
    inFlight += 1;
    maxInFlight = Math.max(maxInFlight, inFlight);
    try {
      await new Promise((resolve) => setTimeout(resolve, 1));
      const answer = answers[uri.pathname];
      if (answer === undefined) {
        return { statusCode: 404, contentType: "text/plain", body: Buffer.alloc(0), location: null };
      }
      return {
        statusCode: answer.statusCode ?? 200,
        contentType: answer.contentType ?? "text/html",
        body: Buffer.from(answer.body ?? ""),
        location: null,
      };
    } finally {
      inFlight -= 1;
    }
  };

  return {
    requested,
    read,
    get maxInFlight() {
      return maxInFlight;
    },
    pageRequestCount() {
      return requested.filter((entry) => !entry.endsWith("/robots.txt") && !entry.endsWith("/sitemap.xml")).length;
    },
  };
}

/** Options for a list crawl over the fake site. */
function listOptions(site, urls) {
  return { siteUrl: SITE, sourceKind: "list", urls, fetchImpl: site.read, timeoutSeconds: 2 };
}

/** Options for a sitemap crawl over the fake site. */
function sitemapOptions(site) {
  return { siteUrl: SITE, sourceKind: "sitemap", sitemapUrl: `${SITE}sitemap.xml`, fetchImpl: site.read, timeoutSeconds: 2 };
}

// Proves a 60-URL sitemap with a page cap of 25 fetches exactly 25 pages and counts the other 35.
test("sixty-url sitemap with maxPages 25 fetches exactly 25", async () => {
  const answers = {};
  const urls = [];
  for (let index = 0; index < 60; index += 1) {
    urls.push(`${SITE}page-${index}`);
    answers[`/page-${index}`] = { body: page(`page ${index}`) };
  }
  answers["/sitemap.xml"] = { body: sitemap(urls), contentType: "application/xml" };
  const site = fakeSite(answers);

  const result = await auditSite(SITE, sitemapOptions(site));

  assert.equal(result.pagesAudited, 25);
  assert.equal(site.pageRequestCount(), 25);
  assert.equal(result.pagesSkippedByCap, 35);
});

// Proves a sitemap entry on another host is never requested and is reported instead.
test("a foreign host in the sitemap is never requested", async () => {
  const site = fakeSite({
    "/": { body: page("home") },
    "/sitemap.xml": { body: sitemap([SITE, "https://other.example/away"]), contentType: "application/xml" },
  });

  const result = await crawlPlanned(SITE, sitemapOptions(site));

  assert.equal(site.requested.some((entry) => entry.startsWith("other.example")), false);
  assert.equal(result.pages.length, 1);
  assert.equal(result.siteFindings.some((finding) => finding.ruleId === "foreign-host"), true);
});

// Proves a private address in the list is never requested and counts as a page that could not be read.
test("a private address URL is never requested", async () => {
  const site = fakeSite({ "/": { body: page("home") } });

  const result = await auditSite(SITE, listOptions(site, [SITE, "http://10.0.0.5/"]));

  assert.equal(site.requested.some((entry) => entry.startsWith("10.0.0.5")), false);
  assert.equal(result.pagesFailed, 1);
  assert.equal(result.siteFindings.some((finding) => finding.ruleId === "page.failed"), true);
});

// Proves a page that is not HTML is left out of the rules and reported with its own finding.
test("a non-HTML page is skipped with a finding", async () => {
  const site = fakeSite({ "/": { body: page("home") }, "/guide.pdf": { body: "%PDF-1.7", contentType: "application/pdf" } });

  const result = await auditSite(SITE, listOptions(site, [SITE, `${SITE}guide.pdf`]));

  assert.equal(site.pageRequestCount(), 2);
  assert.equal(result.pages[1].findings.length, 0);
  assert.equal(result.siteFindings.some((finding) => finding.ruleId === "page.not-html"), true);
});

// Proves a page that answers 404 is counted in pagesFailed and reported.
test("a 404 page counts as failed", async () => {
  const site = fakeSite({ "/": { body: page("home") } });

  const result = await auditSite(SITE, listOptions(site, [SITE, `${SITE}gone`]));

  assert.equal(result.pagesFailed, 1);
  assert.equal(result.pages[1].statusCode, 404);
});

// Proves a path robots.txt disallows is not fetched and is counted instead.
test("a robots disallow is honored", async () => {
  const site = fakeSite({
    "/robots.txt": { body: "User-agent: *\nDisallow: /private\n", contentType: "text/plain" },
    "/": { body: page("home") },
    "/private/a": { body: page("private") },
  });

  const result = await auditSite(SITE, listOptions(site, [SITE, `${SITE}private/a`]));

  assert.equal(site.requested.includes("example.com/private/a"), false);
  assert.equal(result.pagesSkippedByRobots, 1);
  assert.equal(result.siteFindings.some((finding) => finding.ruleId === "robots.disallowed"), true);
});

// Proves a robots.txt that answers 500 stops every page, as RFC 9309 says it must.
test("a robots 500 skips all pages", async () => {
  const site = fakeSite({ "/robots.txt": { statusCode: 500, body: "" }, "/": { body: page("home") } });

  const result = await auditSite(SITE, listOptions(site, [SITE]));

  assert.equal(site.pageRequestCount(), 0);
  assert.equal(result.pagesAudited, 0);
  assert.equal(result.pagesSkippedByRobots, 1);
  assert.equal(result.siteFindings.some((finding) => finding.ruleId === "robots.unavailable"), true);
});

// Proves respectRobots false reads a disallowed page and never asks for robots.txt.
test("respectRobots false fetches a disallowed page", async () => {
  const site = fakeSite({
    "/robots.txt": { body: "User-agent: *\nDisallow: /\n", contentType: "text/plain" },
    "/private/a": { body: page("private") },
  });

  const options = listOptions(site, [`${SITE}private/a`]);
  options.respectRobots = false;
  const result = await auditSite(SITE, options);

  assert.equal(site.requested.some((entry) => entry.endsWith("/robots.txt")), false);
  assert.equal(result.pagesAudited, 1);
  assert.equal(result.pagesSkippedByRobots, 0);
});

// Proves a page over the byte cap is cut, flagged on the page and reported once on the site.
test("a truncated page is flagged", async () => {
  const longPage = `<html lang="en"><head><title>long</title></head><body><main><h1>long</h1>${"x".repeat(5000)}</main></body></html>`;
  const site = fakeSite({ "/long": { body: longPage } });

  const options = listOptions(site, [`${SITE}long`]);
  options.maxPageBytes = 1000;
  const result = await auditSite(SITE, options);

  assert.equal(result.pages[0].truncated, true);
  assert.equal(result.siteFindings.some((finding) => finding.ruleId === "page.truncated"), true);
});

// Proves two runs over one site give byte-identical JSON, so a stored run can be diffed against the next.
test("two runs give byte-identical JSON", async () => {
  const site = fakeSite({ "/": { body: page("home") }, "/about": { body: page("about") } });
  const urls = [SITE, `${SITE}about`];

  const first = await auditSite(SITE, listOptions(site, urls));
  const second = await auditSite(SITE, listOptions(site, urls));

  assert.equal(toJson(first), toJson(second));
  assert.equal(JSON.parse(toJson(first)).pagesAudited, 2);
});

// Proves no more than the concurrency limit is in flight at once, so a crawl is polite to one server.
test("the concurrency bound is respected", async () => {
  const answers = {};
  const urls = [];
  for (let index = 0; index < 12; index += 1) {
    urls.push(`${SITE}page-${index}`);
    answers[`/page-${index}`] = { body: page(`page ${index}`) };
  }
  const site = fakeSite(answers);
  const options = listOptions(site, urls);
  options.concurrency = 3;

  const result = await auditSite(SITE, options);

  assert.equal(result.pagesAudited, 12);
  assert.ok(site.maxInFlight >= 1 && site.maxInFlight <= 3, `max in flight was ${site.maxInFlight}`);
});

// Proves a page cap of 0 is refused, instead of reading nothing or a whole site.
test("maxPages 0 is refused", async () => {
  const site = fakeSite({});
  const options = listOptions(site, [SITE]);
  options.maxPages = 0;

  await assert.rejects(() => crawlPlanned(SITE, options), /maxPages/);
});

// Proves a page cap above the ceiling is refused, as the issue's 500 limit says.
test("maxPages 501 is refused", async () => {
  const site = fakeSite({});
  const options = listOptions(site, [SITE]);
  options.maxPages = 501;

  await assert.rejects(() => crawlPlanned(SITE, options), /maxPages/);
});

// Proves a concurrency of 17 is refused, so a crawl cannot open more than 16 requests.
test("concurrency 17 is refused", async () => {
  const site = fakeSite({});
  const options = listOptions(site, [SITE]);
  options.concurrency = 17;

  await assert.rejects(() => crawlPlanned(SITE, options), /concurrency/);
});

// Proves a sitemap crawl with no sitemap URL is refused, instead of guessing a path.
test("a sitemap crawl with no sitemap URL is refused", async () => {
  const site = fakeSite({});

  await assert.rejects(
    () => crawlPlanned(SITE, { siteUrl: SITE, sourceKind: "sitemap", fetchImpl: site.read }),
    /sitemapUrl/,
  );
});

// Proves a negative delay is refused, so politeness cannot be turned into a negative wait.
test("a negative delay is refused", async () => {
  const site = fakeSite({});
  const options = listOptions(site, [SITE]);
  options.delayBetweenRequestsMs = -1;

  await assert.rejects(() => crawlPlanned(SITE, options), /delayBetweenRequestsMs/);
});
