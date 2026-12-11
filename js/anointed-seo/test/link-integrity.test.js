// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { test } from "node:test";
import assert from "node:assert/strict";
import { auditSite } from "../src/audit.js";

const ORIGIN = "https://example.com";
const PUBLIC_ADDRESSES = ["93.184.216.34"];

function page(canonical) {
  const link = canonical ? `<link rel="canonical" href="${canonical}">` : "";
  return `<html><head><title>Example page</title>${link}</head></html>`;
}

function sitemap(...urls) {
  const entries = urls.map((url) => `<url><loc>${url}</loc></url>`).join("");
  return `<?xml version="1.0" encoding="UTF-8"?><urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">${entries}</urlset>`;
}

/** A fake site with exact URL answers, a default 404, a request log and an in-flight high water mark. */
function emptySite() {
  return {
    routes: new Map(),
    requests: [],
    inFlight: 0,
    maxInFlight: 0,
    with(url, route = {}) {
      this.routes.set(url, { status: 200, ...route });
      return this;
    },
    redirect(url, location, status = 301) {
      this.routes.set(url, { status, location });
      return this;
    },
    fail(url, error) {
      this.routes.set(url, { error });
      return this;
    },
  };
}

/** The conventional files of a site whose sitemap lists the given URLs. */
function site(...sitemapUrls) {
  return emptySite()
    .with(`${ORIGIN}/`, { body: page(`${ORIGIN}/`), contentType: "text/html" })
    .with(`${ORIGIN}/robots.txt`, { body: "User-agent: *\nAllow: /\n", contentType: "text/plain" })
    .with(`${ORIGIN}/sitemap.xml`, { body: sitemap(...sitemapUrls), contentType: "application/xml" })
    .with(`${ORIGIN}/llms.txt`, { body: "# Example\n", contentType: "text/plain" })
    .with(`${ORIGIN}/llms.json`, { body: '{"title":"Example"}', contentType: "application/json" })
    .with(`${ORIGIN}/openai.json`, { body: '{"products":[]}', contentType: "application/json" });
}

/** A sitemap index that names the given child sitemap URLs. */
function indexXml(...children) {
  const entries = children.map((url) => `<sitemap><loc>${url}</loc></sitemap>`).join("");
  return `<?xml version="1.0" encoding="UTF-8"?><sitemapindex xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">${entries}</sitemapindex>`;
}

/** The conventional files of a site whose sitemap is an index of the given child sitemap URLs. */
function siteIndex(...children) {
  return emptySite()
    .with(`${ORIGIN}/`, { body: page(`${ORIGIN}/`), contentType: "text/html" })
    .with(`${ORIGIN}/robots.txt`, { body: "User-agent: *\nAllow: /\n", contentType: "text/plain" })
    .with(`${ORIGIN}/sitemap.xml`, { body: indexXml(...children), contentType: "application/xml" })
    .with(`${ORIGIN}/llms.txt`, { body: "# Example\n", contentType: "text/plain" })
    .with(`${ORIGIN}/llms.json`, { body: '{"title":"Example"}', contentType: "application/json" })
    .with(`${ORIGIN}/openai.json`, { body: '{"products":[]}', contentType: "application/json" });
}

function fetchFor(fake) {
  return async (url) => {
    fake.requests.push(url);
    fake.inFlight += 1;
    fake.maxInFlight = Math.max(fake.maxInFlight, fake.inFlight);
    try {
      const route = fake.routes.get(url);
      if (!route) {
        return new Response("not found", { status: 404 });
      }
      if (route.delay) {
        await new Promise((resolve) => setTimeout(resolve, route.delay));
      }
      if (route.error) {
        throw route.error;
      }
      if (route.location) {
        return new Response(null, { status: route.status ?? 301, headers: { location: route.location } });
      }
      const headers = route.contentType ? { "content-type": route.contentType } : {};
      return new Response(route.body ?? "", { status: route.status ?? 200, headers });
    } finally {
      fake.inFlight -= 1;
    }
  };
}

function audit(fake, options = {}) {
  return auditSite(`${ORIGIN}/`, {
    fetch: fetchFor(fake),
    resolveHost: async () => PUBLIC_ADDRESSES,
    checkMarkdown: false,
    ...options,
  });
}

function find(result, code) {
  return result.report.findings.filter((finding) => finding.code === code);
}

function isLinkFinding(code) {
  return (
    code.startsWith("audit.sitemap-url") ||
    code.startsWith("audit.canonical") ||
    code === "audit.redirect-canonical-loop" ||
    code === "audit.links.capped"
  );
}

/**
 * Proves a sitemap of three URLs that all answer 200 with self canonicals reports no link finding.
 */
test("CleanSitemap_NoNewFindings", async () => {
  const fake = site(`${ORIGIN}/a`, `${ORIGIN}/b`, `${ORIGIN}/c`)
    .with(`${ORIGIN}/a`, { body: page(`${ORIGIN}/a`) })
    .with(`${ORIGIN}/b`, { body: page(`${ORIGIN}/b`) })
    .with(`${ORIGIN}/c`, { body: page(`${ORIGIN}/c`) });

  const result = await audit(fake);

  assert.deepEqual(result.report.findings.filter((finding) => isLinkFinding(finding.code)), []);
});

/**
 * Proves the /services case the trial missed: a sitemap URL that redirects to its trailing-slash form whose canonical
 * points back reports one redirect and one redirect-canonical loop, never a canonical redirect as well.
 */
test("TrailingSlashRedirectWithCanonicalBack_ReportsRedirectAndLoop", async () => {
  const fake = site(`${ORIGIN}/services`)
    .redirect(`${ORIGIN}/services`, `${ORIGIN}/services/`, 301)
    .with(`${ORIGIN}/services/`, { body: page(`${ORIGIN}/services`) });

  const result = await audit(fake);

  assert.equal(find(result, "audit.sitemap-url.redirect").length, 1);
  assert.equal(find(result, "audit.redirect-canonical-loop").length, 1);
  assert.equal(find(result, "audit.canonical.redirect").length, 0);
  assert.equal(find(result, "audit.sitemap-url.status").length, 0);
});

/**
 * Proves a sitemap URL that answers 404 is an audit.sitemap-url.status Error naming the status.
 */
test("NotFound_ReportsStatus", async () => {
  const fake = site(`${ORIGIN}/gone`);

  const result = await audit(fake);

  const [finding] = find(result, "audit.sitemap-url.status");
  assert.ok(finding);
  assert.equal(finding.severity, "error");
  assert.match(finding.message, /404/);
  assert.match(finding.message, new RegExp(`${ORIGIN}/gone`));
});

/**
 * Proves a sitemap URL whose request fails is an audit.sitemap-url.unreachable Error carrying the reason.
 */
test("Timeout_ReportsUnreachable", async () => {
  const fake = site(`${ORIGIN}/slow`).fail(`${ORIGIN}/slow`, new Error("the request timed out"));

  const result = await audit(fake);

  const [finding] = find(result, "audit.sitemap-url.unreachable");
  assert.ok(finding);
  assert.equal(finding.severity, "error");
  assert.match(finding.message, /timed out/);
});

/**
 * Proves a <loc> on another host is a Warning and is never requested, so a sitemap cannot make the audit fetch a
 * third-party site.
 */
test("ForeignHostLoc_ReportsForeignHostAndMakesNoRequest", async () => {
  const fake = site("https://other.example/page", `${ORIGIN}/a`).with(`${ORIGIN}/a`, { body: page(`${ORIGIN}/a`) });

  const result = await audit(fake);

  const [finding] = find(result, "audit.sitemap-url.foreign-host");
  assert.ok(finding);
  assert.equal(finding.severity, "warning");
  assert.ok(!fake.requests.some((url) => url.includes("other.example")));
});

/**
 * Proves a canonical target that answers 301 is an audit.canonical.redirect Warning.
 */
test("CanonicalRedirects_ReportsCanonicalRedirect", async () => {
  const fake = site(`${ORIGIN}/a`)
    .with(`${ORIGIN}/a`, { body: page(`${ORIGIN}/target`) })
    .redirect(`${ORIGIN}/target`, `${ORIGIN}/final`, 301);

  const result = await audit(fake);

  const [finding] = find(result, "audit.canonical.redirect");
  assert.ok(finding);
  assert.equal(finding.severity, "warning");
  assert.match(finding.message, new RegExp(`${ORIGIN}/target`));
});

/**
 * Proves a canonical target that answers 404 is an audit.canonical.status Error.
 */
test("CanonicalNotFound_ReportsCanonicalStatus", async () => {
  const fake = site(`${ORIGIN}/a`).with(`${ORIGIN}/a`, { body: page(`${ORIGIN}/missing`) });

  const result = await audit(fake);

  const [finding] = find(result, "audit.canonical.status");
  assert.ok(finding);
  assert.equal(finding.severity, "error");
  assert.match(finding.message, new RegExp(`${ORIGIN}/missing`));
  assert.match(finding.message, /404/);
});

/**
 * Proves two pages that canonicalize to each other report one audit.canonical.loop, not one per page.
 */
test("MutualCanonicals_ReportsCanonicalLoop", async () => {
  const fake = site(`${ORIGIN}/a`, `${ORIGIN}/b`)
    .with(`${ORIGIN}/a`, { body: page(`${ORIGIN}/b`) })
    .with(`${ORIGIN}/b`, { body: page(`${ORIGIN}/a`) });

  const result = await audit(fake);

  const [finding, ...rest] = find(result, "audit.canonical.loop");
  assert.ok(finding);
  assert.equal(rest.length, 0);
  assert.equal(finding.severity, "error");
  assert.match(finding.message, new RegExp(`${ORIGIN}/a`));
  assert.match(finding.message, new RegExp(`${ORIGIN}/b`));
});

/**
 * Proves the MaxUrls cap is honest: 120 sitemap URLs with MaxUrls 50 request exactly 50 of them and add one
 * audit.links.capped Info naming how many were checked and skipped.
 */
test("Cap50Of120_Requests50SitemapUrlsAndAddsCapped", async () => {
  const urls = Array.from({ length: 120 }, (_, index) => `${ORIGIN}/page-${index}`);
  const fake = emptySite()
    .with(`${ORIGIN}/`, { body: page(`${ORIGIN}/`), contentType: "text/html" })
    .with(`${ORIGIN}/robots.txt`, { body: "User-agent: *\nAllow: /\n", contentType: "text/plain" })
    .with(`${ORIGIN}/llms.txt`, { body: "# Example\n", contentType: "text/plain" })
    .with(`${ORIGIN}/llms.json`, { body: '{"title":"Example"}', contentType: "application/json" })
    .with(`${ORIGIN}/openai.json`, { body: '{"products":[]}', contentType: "application/json" })
    .with(`${ORIGIN}/sitemap.xml`, { body: sitemap(...urls), contentType: "application/xml" });
  for (const url of urls) {
    fake.with(url, { body: page(url) });
  }

  const result = await audit(fake);

  const requested = fake.requests.filter((url) => url.startsWith(`${ORIGIN}/page-`)).length;
  assert.equal(requested, 50);
  const [capped] = find(result, "audit.links.capped");
  assert.ok(capped);
  assert.equal(capped.severity, "info");
  assert.match(capped.message, /Checked 50 of 120 sitemap URLs/);
  assert.match(capped.message, /70 were skipped/);
});

/**
 * Proves MaxUrls 0 turns the step off: no sitemap URL is requested and no cap finding is added.
 */
test("MaxUrlsZero_MakesNoExtraRequest", async () => {
  const fake = site(`${ORIGIN}/a`).with(`${ORIGIN}/a`, { body: page(`${ORIGIN}/a`) });

  const result = await audit(fake, { maxUrls: 0 });

  assert.ok(!fake.requests.includes(`${ORIGIN}/a`));
  assert.deepEqual(result.report.findings.filter((finding) => isLinkFinding(finding.code)), []);
});

/**
 * Proves the worker pool never has more than the configured concurrency of requests in flight.
 */
test("ConcurrencyNeverExceedsSetting", async () => {
  const urls = Array.from({ length: 6 }, (_, index) => `${ORIGIN}/slow-${index}`);
  const fake = emptySite()
    .with(`${ORIGIN}/`, { body: page(`${ORIGIN}/`), contentType: "text/html" })
    .with(`${ORIGIN}/robots.txt`, { body: "User-agent: *\nAllow: /\n", contentType: "text/plain" })
    .with(`${ORIGIN}/llms.txt`, { body: "# Example\n", contentType: "text/plain" })
    .with(`${ORIGIN}/llms.json`, { body: '{"title":"Example"}', contentType: "application/json" })
    .with(`${ORIGIN}/openai.json`, { body: '{"products":[]}', contentType: "application/json" })
    .with(`${ORIGIN}/sitemap.xml`, { body: sitemap(...urls), contentType: "application/xml" });
  for (const url of urls) {
    fake.with(url, { body: page(url), delay: 40 });
  }

  await audit(fake, { concurrency: 4 });

  assert.ok(fake.maxInFlight <= 4, `max in flight was ${fake.maxInFlight}`);
  assert.ok(fake.maxInFlight > 1, "the links were checked one at a time, so concurrency was not exercised");
});

/**
 * Proves findings are added in sitemap order even when a later URL answers first.
 */
test("OutputOrderEqualsSitemapOrder", async () => {
  const fake = emptySite()
    .with(`${ORIGIN}/`, { body: page(`${ORIGIN}/`), contentType: "text/html" })
    .with(`${ORIGIN}/robots.txt`, { body: "User-agent: *\nAllow: /\n", contentType: "text/plain" })
    .with(`${ORIGIN}/llms.txt`, { body: "# Example\n", contentType: "text/plain" })
    .with(`${ORIGIN}/llms.json`, { body: '{"title":"Example"}', contentType: "application/json" })
    .with(`${ORIGIN}/openai.json`, { body: '{"products":[]}', contentType: "application/json" })
    .with(`${ORIGIN}/first`, { status: 404, delay: 60 })
    .with(`${ORIGIN}/second`, { status: 404, delay: 30 })
    .with(`${ORIGIN}/sitemap.xml`, {
      body: sitemap(`${ORIGIN}/first`, `${ORIGIN}/second`, `${ORIGIN}/third`),
      contentType: "application/xml",
    });

  const result = await audit(fake);

  assert.deepEqual(
    find(result, "audit.sitemap-url.status").map((finding) => finding.page),
    [`${ORIGIN}/first`, `${ORIGIN}/second`, `${ORIGIN}/third`],
  );
});

/**
 * Proves a <loc> on a loopback address is refused with the existing blocked finding and never requested.
 */
test("PrivateLoc_NotRequestedAndReportedBlocked", async () => {
  const fake = site("http://127.0.0.1/admin");

  const result = await audit(fake);

  assert.ok(!fake.requests.some((url) => url.includes("127.0.0.1")));
  assert.ok(find(result, "audit.fetch.blocked").length > 0);
  assert.equal(find(result, "audit.sitemap-url.unreachable").length, 0);
});

/**
 * Proves the page cap applies to a sitemap URL: a 5 MB body is read only up to maxPageBytes, so a canonical past the
 * cap is never seen and its target is never requested.
 */
test("OversizeBody_ReadOnlyToMaxPageBytes", async () => {
  const body = `<html><head>${"x".repeat(5_000_000)}<link rel="canonical" href="${ORIGIN}/deep"></head></html>`;
  const fake = site(`${ORIGIN}/big`).with(`${ORIGIN}/big`, { body, contentType: "text/html" });

  const result = await audit(fake, { maxPageBytes: 1000 });

  assert.ok(!fake.requests.includes(`${ORIGIN}/deep`));
  assert.equal(find(result, "audit.canonical.status").length, 0);
  assert.equal(find(result, "audit.canonical.redirect").length, 0);
});

/**
 * Proves a negative maxUrls is refused before any request instead of being clamped.
 */
test("NegativeMaxUrls_Throws", async () => {
  const fake = site(`${ORIGIN}/a`);

  await assert.rejects(() => audit(fake, { maxUrls: -1 }), RangeError);
  assert.deepEqual(fake.requests, []);
});

/**
 * Proves a child sitemap that is not well-formed XML is reported as sitemap.invalid naming the child, exactly as the
 * .NET audit does.
 */
test("MalformedChildSitemap_ReportsSitemapInvalid", async () => {
  const child = `${ORIGIN}/sitemap-pages.xml`;
  const fake = siteIndex(child).with(child, {
    body: `<urlset><url><loc>${ORIGIN}/a</loc>`,
    contentType: "application/xml",
  });

  const result = await audit(fake);

  const [finding] = find(result, "sitemap.invalid");
  assert.ok(finding);
  assert.equal(finding.severity, "error");
  assert.equal(finding.page, child);
  assert.match(finding.message, /not valid XML/);
});

/**
 * Proves a child sitemap that answers 404 is reported as sitemap.unreadable instead of being skipped, so its URLs
 * cannot vanish from the check without a trace.
 */
test("NotFoundChildSitemap_ReportsUnreadable", async () => {
  const child = `${ORIGIN}/sitemap-pages.xml`;
  const fake = siteIndex(child);

  const result = await audit(fake);

  const [finding] = find(result, "sitemap.unreadable");
  assert.ok(finding);
  assert.equal(finding.severity, "error");
  assert.equal(finding.page, child);
  assert.match(finding.message, /it answered 404/);
});

/**
 * Proves a child sitemap whose request fails is reported as sitemap.unreadable with the reason.
 */
test("FailedChildSitemap_ReportsUnreadable", async () => {
  const child = `${ORIGIN}/sitemap-pages.xml`;
  const fake = siteIndex(child).fail(child, new Error("connection refused"));

  const result = await audit(fake);

  const [finding] = find(result, "sitemap.unreadable");
  assert.ok(finding);
  assert.equal(finding.page, child);
  assert.match(finding.message, /connection refused/);
});

/**
 * Proves a child sitemap on a private address is reported as blocked and is never requested.
 */
test("BlockedChildSitemap_ReportsBlocked", async () => {
  const child = "http://127.0.0.1/sitemap-pages.xml";
  const fake = siteIndex(child);

  const result = await audit(fake);

  assert.ok(!fake.requests.some((url) => url.includes("127.0.0.1")));
  const [finding] = find(result, "audit.fetch.blocked");
  assert.ok(finding);
  assert.equal(finding.page, child);
});

/**
 * Proves a child sitemap over the read cap is reported as sitemap.unreadable naming the cap instead of being skipped.
 */
test("OversizeChildSitemap_ReportsUnreadable", async () => {
  const child = `${ORIGIN}/sitemap-pages.xml`;
  const fake = siteIndex(child).with(child, {
    body: `<urlset>${"x".repeat(5000)}</urlset>`,
    contentType: "application/xml",
  });

  const result = await audit(fake, { maxFileBytes: 1000 });

  const [finding] = find(result, "sitemap.unreadable");
  assert.ok(finding);
  assert.equal(finding.page, child);
  assert.match(finding.message, /1000 byte read cap/);
});

/**
 * Proves a redirect target that cannot be fetched is reported as audit.sitemap-url.unreachable naming the target, so
 * the loop check never stops silently.
 */
test("RedirectTargetFails_ReportsUnreachable", async () => {
  const fake = site(`${ORIGIN}/a`)
    .redirect(`${ORIGIN}/a`, `${ORIGIN}/next`, 301)
    .fail(`${ORIGIN}/next`, new Error("connection refused"));

  const result = await audit(fake);

  assert.equal(find(result, "audit.sitemap-url.redirect").length, 1);
  const [finding] = find(result, "audit.sitemap-url.unreachable");
  assert.ok(finding);
  assert.equal(finding.severity, "error");
  assert.equal(finding.page, `${ORIGIN}/a`);
  assert.match(finding.message, /The redirect target https:\/\/example\.com\/next/);
  assert.match(finding.message, /connection refused/);
});

/**
 * Proves a concurrency outside 1 to 16 is refused before any request instead of being clamped.
 */
test("ConcurrencyOutOfRange_Throws", async () => {
  for (const concurrency of [0, 17]) {
    const fake = site(`${ORIGIN}/a`);
    await assert.rejects(() => audit(fake, { concurrency }), RangeError);
    assert.deepEqual(fake.requests, []);
  }
});
