// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { test } from "node:test";
import assert from "node:assert/strict";
import { auditPages } from "../src/audit.js";

const ORIGIN = "https://example.com";
const DESCRIPTION = "A description that is long enough to be complete: pricing, documentation and the API reference for Example.";
const LONG_TITLE = "a".repeat(62);
const PUBLIC_RESOLVER = async () => ["93.184.216.34"];

function page(title, description, canonical, extraHead = "") {
  return `<html lang="en"><head><title>${title}</title>`
    + `<meta name="description" content="${description}">`
    + `<link rel="canonical" href="${canonical}">`
    + `<meta name="robots" content="index,follow">`
    + `<meta property="og:title" content="Example"><meta property="og:description" content="Pricing and docs.">`
    + `<meta property="og:image" content="https://example.com/og.png"><meta name="twitter:card" content="summary">`
    + extraHead
    + `</head><body><script type="application/ld+json">{"@context":"https://schema.org","@type":"WebPage"}</script></body></html>`;
}

function sitemap(urls) {
  return `<?xml version="1.0" encoding="UTF-8"?><urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">`
    + urls.map((url) => `<url><loc>${url}</loc></url>`).join("")
    + "</urlset>";
}

function answer(body, contentType = "text/html", status = 200, headers = {}) {
  return new Response(body, { status, headers: { "content-type": contentType, ...headers } });
}

/** A fake site: every request is logged and the in-flight count is tracked, so tests can assert both. */
function fakeSite(routes) {
  const requests = [];
  let inFlight = 0;
  let maxInFlight = 0;
  const fetchImpl = async (url, init = {}) => {
    const target = typeof url === "string" ? url : url.url;
    requests.push(target);
    inFlight += 1;
    maxInFlight = Math.max(maxInFlight, inFlight);
    try {
      await new Promise((resolve) => setTimeout(resolve, 2));
      const route = routes[target];
      if (!route) {
        return answer("missing", "text/plain", 404);
      }
      return await route(init);
    } finally {
      inFlight -= 1;
    }
  };
  return {
    fetchImpl,
    requests,
    get maxInFlight() {
      return maxInFlight;
    },
  };
}

function site(extraRoutes = {}) {
  const routes = {
    [`${ORIGIN}/robots.txt`]: () => answer("User-agent: *\nAllow: /\nSitemap: https://example.com/sitemap.xml\nUser-agent: GPTBot\nDisallow: /\n", "text/plain"),
    [`${ORIGIN}/sitemap.xml`]: () => answer(sitemap([]), "application/xml"),
    [`${ORIGIN}/llms.txt`]: () => answer("# Example\n", "text/plain"),
    [`${ORIGIN}/llms.json`]: () => answer('{"title":"Example"}', "application/json"),
    [`${ORIGIN}/openai.json`]: () => answer('{"products":[]}', "application/json"),
    [`${ORIGIN}/`]: (init) => {
      const accept = new Headers(init.headers || {}).get("accept") || "";
      if (accept.includes("text/markdown")) {
        return answer("# Example\n", "text/markdown", 200, { vary: "Accept" });
      }
      return answer(page("A complete page title for the site", DESCRIPTION, `${ORIGIN}/`));
    },
    ...extraRoutes,
  };
  return routes;
}

/**
 * Proves three sitemap pages land in order with the title and duplicate-description findings on the right pages.
 */
test("ThreePages_FindingsOnRightPagesAndSummaryCounts", async () => {
  const handler = fakeSite(site({
    [`${ORIGIN}/one`]: () => answer(page(LONG_TITLE, "Short.", `${ORIGIN}/one`)),
    [`${ORIGIN}/two`]: () => answer(page("A complete page title for the second page", DESCRIPTION, `${ORIGIN}/two`, '<meta name="description" content="A second description that conflicts with the first one on this page.">')),
    [`${ORIGIN}/three`]: () => answer(page("A complete page title for the third page", DESCRIPTION, `${ORIGIN}/three`)),
    [`${ORIGIN}/sitemap.xml`]: () => answer(sitemap([`${ORIGIN}/one`, `${ORIGIN}/two`, `${ORIGIN}/three`]), "application/xml"),
  }));

  const result = await auditPages(`${ORIGIN}/`, {
    fetch: handler.fetchImpl,
    resolveHost: PUBLIC_RESOLVER,
    checkLinks: false,
    pages: { source: "sitemap", maxPages: 3 },
  });

  assert.equal(result.pages.length, 3);
  assert.equal(result.pages[0].url, `${ORIGIN}/one`);
  assert.ok(result.pages[0].findings.some((finding) => finding.code === "meta.title.long"));
  assert.ok(!result.pages[0].findings.some((finding) => finding.code === "meta.description.multiple"));
  assert.ok(result.pages[1].findings.some((finding) => finding.code === "meta.description.multiple"));
  assert.ok(!result.pages[1].findings.some((finding) => finding.code === "meta.title.long"));
  assert.ok(result.pages[2].score > result.pages[0].score);
  assert.equal(result.summary.pagesAudited, 3);
  assert.equal(result.summary.pagesFailed, 0);
});

/** Proves the cap fetches exactly MaxPages pages, reports the skipped count and adds the capped finding. */
test("Cap25Of60_Fetches25SkipsAndCaps", async () => {
  const urls = Array.from({ length: 60 }, (_, index) => `${ORIGIN}/page-${index}`);
  const routes = site({ [`${ORIGIN}/sitemap.xml`]: () => answer(sitemap(urls), "application/xml") });
  for (const url of urls) {
    routes[url] = () => answer(page(`A complete page title for page number ${url}`, DESCRIPTION, url));
  }
  const handler = fakeSite(routes);

  const result = await auditPages(`${ORIGIN}/`, {
    fetch: handler.fetchImpl,
    resolveHost: PUBLIC_RESOLVER,
    checkLinks: false,
    pages: { source: "sitemap", maxPages: 25 },
  });

  assert.equal(result.pages.length, 25);
  assert.equal(result.summary.pagesSkippedByCap, 35);
  assert.ok(result.findings.some((finding) => finding.code === "audit.pages.capped"));
  assert.equal(handler.requests.filter((url) => url.includes("/page-")).length, 25);
});

/** Proves link integrity gets the capped page list, so a URL skipped by MaxPages is never requested. */
test("Cap25Of60_WithLinkIntegrity_RequestsOnly25Pages", async () => {
  const urls = Array.from({ length: 60 }, (_, index) => `${ORIGIN}/page-${index}`);
  const routes = site({ [`${ORIGIN}/sitemap.xml`]: () => answer(sitemap(urls), "application/xml") });
  for (const url of urls) {
    routes[url] = () => answer(page(`A complete page title for page number ${url}`, DESCRIPTION, url));
  }
  const handler = fakeSite(routes);

  const result = await auditPages(`${ORIGIN}/`, {
    fetch: handler.fetchImpl,
    resolveHost: PUBLIC_RESOLVER,
    pages: { source: "sitemap", maxPages: 25 },
  });

  assert.equal(result.pages.length, 25);
  assert.equal(result.summary.pagesSkippedByCap, 35);
  assert.equal(handler.requests.filter((url) => url.includes("/page-")).length, 25);
});

/** Proves MaxPages 0 and 501 are refused, not clamped. */
test("MaxPagesOutOfRange_Throws", async () => {
  const handler = fakeSite(site());
  await assert.rejects(
    auditPages(`${ORIGIN}/`, { fetch: handler.fetchImpl, resolveHost: PUBLIC_RESOLVER, pages: { source: "sitemap", maxPages: 0 } }),
    RangeError,
  );
  await assert.rejects(
    auditPages(`${ORIGIN}/`, { fetch: handler.fetchImpl, resolveHost: PUBLIC_RESOLVER, pages: { source: "sitemap", maxPages: 501 } }),
    RangeError,
  );
});

/** Proves an unset source is refused, because no hidden default chooses the mode. */
test("NullSource_Throws", async () => {
  const handler = fakeSite(site());
  await assert.rejects(
    auditPages(`${ORIGIN}/`, { fetch: handler.fetchImpl, resolveHost: PUBLIC_RESOLVER, pages: { maxPages: 25 } }),
    TypeError,
  );
});

/** Proves a list-mode URL on another host is never requested and yields the foreign-host finding. */
test("ListModeForeignHost_NotRequested", async () => {
  const handler = fakeSite(site({
    [`${ORIGIN}/one`]: () => answer(page("A complete page title for the first page", DESCRIPTION, `${ORIGIN}/one`)),
    [`${ORIGIN}/two`]: () => answer(page("A complete page title for the second page", DESCRIPTION, `${ORIGIN}/two`)),
  }));

  const result = await auditPages(`${ORIGIN}/`, {
    fetch: handler.fetchImpl,
    resolveHost: PUBLIC_RESOLVER,
    checkLinks: false,
    pages: { source: "list", urls: [`${ORIGIN}/one`, "https://other.example/page", `${ORIGIN}/two`] },
  });

  assert.equal(result.pages.length, 2);
  assert.ok(!handler.requests.some((url) => url.includes("other.example")));
  assert.ok(result.findings.some((finding) => finding.code === "audit.page.foreign-host"));
});

/** Proves a 404 page reports unreachable and counts in pagesFailed. */
test("NotFoundPage_UnreachableAndCountsFailed", async () => {
  const handler = fakeSite(site());

  const result = await auditPages(`${ORIGIN}/`, {
    fetch: handler.fetchImpl,
    resolveHost: PUBLIC_RESOLVER,
    checkLinks: false,
    pages: { source: "list", urls: [`${ORIGIN}/missing`] },
  });

  assert.equal(result.pages.length, 1);
  assert.ok(result.pages[0].findings.some((finding) => finding.code === "audit.page.unreachable"));
  assert.equal(result.summary.pagesFailed, 1);
});

/** Proves a redirect reports the final URL and the redirect count on the page entry. */
test("RedirectedPage_ReportsRedirectedWithFinalUrl", async () => {
  const handler = fakeSite(site({
    [`${ORIGIN}/old`]: () => answer("", "text/plain", 301, { location: `${ORIGIN}/new` }),
    [`${ORIGIN}/new`]: () => answer(page("A complete page title for the new page", DESCRIPTION, `${ORIGIN}/new`)),
  }));

  const result = await auditPages(`${ORIGIN}/`, {
    fetch: handler.fetchImpl,
    resolveHost: PUBLIC_RESOLVER,
    checkLinks: false,
    pages: { source: "list", urls: [`${ORIGIN}/old`] },
  });

  assert.equal(result.pages[0].finalUrl, `${ORIGIN}/new`);
  assert.equal(result.pages[0].redirectCount, 1);
  assert.ok(result.pages[0].findings.some((finding) => finding.code === "audit.page.redirected"));
});

/** Proves two pages with the same title produce one cross-page duplicate finding in the summary. */
test("DuplicateTitles_OneCrossPageFinding", async () => {
  const handler = fakeSite(site({
    [`${ORIGIN}/one`]: () => answer(page("A shared page title for two pages", DESCRIPTION, `${ORIGIN}/one`)),
    [`${ORIGIN}/two`]: () => answer(page("A shared page title for two pages", DESCRIPTION, `${ORIGIN}/two`)),
  }));

  const result = await auditPages(`${ORIGIN}/`, {
    fetch: handler.fetchImpl,
    resolveHost: PUBLIC_RESOLVER,
    checkLinks: false,
    pages: { source: "list", urls: [`${ORIGIN}/one`, `${ORIGIN}/two`] },
  });

  assert.equal(result.summary.crossPageFindings.filter((finding) => finding.code === "meta.title.duplicate").length, 1);
});

/** Proves a redirect hop to a private address is refused before it is requested. */
test("PrivateHop_NotRequestedAndBlocked", async () => {
  const handler = fakeSite(site({
    [`${ORIGIN}/old`]: () => answer("", "text/plain", 301, { location: "http://127.0.0.1/private" }),
  }));

  const result = await auditPages(`${ORIGIN}/`, {
    fetch: handler.fetchImpl,
    resolveHost: PUBLIC_RESOLVER,
    checkLinks: false,
    pages: { source: "list", urls: [`${ORIGIN}/old`] },
  });

  assert.ok(!handler.requests.some((url) => url.includes("127.0.0.1")));
  assert.ok(result.pages[0].findings.some((finding) => finding.code === "audit.fetch.blocked"));
});

/** Proves a 5 MB body is read only up to the page byte cap, never buffered whole. */
test("OversizeBody_ReadOnlyToMaxPageBytes", async () => {
  let delivered = 0;
  const big = new ReadableStream({
    pull(controller) {
      const chunk = new TextEncoder().encode("x".repeat(8192));
      delivered += chunk.length;
      controller.enqueue(chunk);
      if (delivered >= 5_000_000) {
        controller.close();
      }
    },
  });
  const handler = fakeSite(site({
    [`${ORIGIN}/big`]: () => new Response(big, { status: 200, headers: { "content-type": "text/html" } }),
  }));

  const result = await auditPages(`${ORIGIN}/`, {
    fetch: handler.fetchImpl,
    resolveHost: PUBLIC_RESOLVER,
    checkLinks: false,
    maxPageBytes: 1000,
    pages: { source: "list", urls: [`${ORIGIN}/big`] },
  });

  assert.equal(result.pages.length, 1);
  assert.ok(delivered < 5_000_000, `read ${delivered} bytes`);
  assert.ok(delivered <= 16_384, `read ${delivered} bytes`);
});

/** Proves the page crawl never has more requests in flight than the configured concurrency. */
test("ConcurrencyNeverExceedsSetting", async () => {
  const urls = Array.from({ length: 8 }, (_, index) => `${ORIGIN}/page-${index}`);
  const routes = site({ [`${ORIGIN}/sitemap.xml`]: () => answer(sitemap(urls), "application/xml") });
  for (const url of urls) {
    routes[url] = () => answer(page(`A complete page title for page number ${url}`, DESCRIPTION, url));
  }
  const handler = fakeSite(routes);

  await auditPages(`${ORIGIN}/`, {
    fetch: handler.fetchImpl,
    resolveHost: PUBLIC_RESOLVER,
    checkLinks: false,
    pages: { source: "sitemap", maxPages: 8, concurrency: 2 },
  });

  assert.ok(handler.maxInFlight <= 2, `max in flight ${handler.maxInFlight}`);
});

/** Proves the page entries keep the source order however the requests finish. */
test("PageOrderEqualsSourceOrder", async () => {
  const handler = fakeSite(site({
    [`${ORIGIN}/a`]: () => answer(page("A complete page title for the first page", DESCRIPTION, `${ORIGIN}/a`)),
    [`${ORIGIN}/b`]: () => answer(page("A complete page title for the second page", DESCRIPTION, `${ORIGIN}/b`)),
    [`${ORIGIN}/c`]: () => answer(page("A complete page title for the third page", DESCRIPTION, `${ORIGIN}/c`)),
  }));

  const result = await auditPages(`${ORIGIN}/`, {
    fetch: handler.fetchImpl,
    resolveHost: PUBLIC_RESOLVER,
    checkLinks: false,
    pages: { source: "list", urls: [`${ORIGIN}/c`, `${ORIGIN}/a`, `${ORIGIN}/b`] },
  });

  assert.deepEqual(result.pages.map((entry) => entry.url), [`${ORIGIN}/c`, `${ORIGIN}/a`, `${ORIGIN}/b`]);
});

/** The .NET fixture in PageAuditTests.TwoRuns_ByteIdenticalJson proves the same string, field for field. */
const expectedJson = `{
  "url": "https://example.com/",
  "score": 100,
  "findings": [],
  "pages": [
    {
      "url": "https://example.com/one",
      "finalUrl": "https://example.com/one",
      "statusCode": 200,
      "redirectCount": 0,
      "score": 100,
      "findings": []
    },
    {
      "url": "https://example.com/two",
      "finalUrl": "https://example.com/two",
      "statusCode": 200,
      "redirectCount": 0,
      "score": 100,
      "findings": []
    }
  ],
  "summary": {
    "pagesAudited": 2,
    "pagesSkippedByCap": 0,
    "pagesFailed": 0,
    "findingsBySeverity": {
      "error": 0,
      "warning": 0,
      "info": 0
    },
    "topFindingCodes": [],
    "worstPages": [
      {
        "url": "https://example.com/one",
        "score": 100
      },
      {
        "url": "https://example.com/two",
        "score": 100
      }
    ],
    "pageScoreAverage": 100,
    "pageScoreMin": 100,
    "crossPageFindings": [
      {
        "code": "meta.description.duplicate",
        "severity": "warning",
        "message": "Description is shared by 2 pages: https://example.com/one, https://example.com/two.",
        "page": "https://example.com/one"
      }
    ]
  }
}`;

/** Proves two runs against the same fake site produce byte-identical JSON, and that the fixture matches .NET. */
test("TwoRuns_ByteIdenticalJson", async () => {
  const handler = fakeSite(site({
    [`${ORIGIN}/one`]: () => answer(page("A complete page title for the first page", DESCRIPTION, `${ORIGIN}/one`)),
    [`${ORIGIN}/two`]: () => answer(page("A complete page title for the second page", DESCRIPTION, `${ORIGIN}/two`)),
  }));
  const pages = { source: "list", urls: [`${ORIGIN}/one`, `${ORIGIN}/two`] };

  const first = await auditPages(`${ORIGIN}/`, { fetch: handler.fetchImpl, resolveHost: PUBLIC_RESOLVER, checkLinks: false, pages });
  const second = await auditPages(`${ORIGIN}/`, { fetch: handler.fetchImpl, resolveHost: PUBLIC_RESOLVER, checkLinks: false, pages });

  assert.equal(first.toJson(), second.toJson());
  assert.equal(first.toJson(), expectedJson);
});

/** Proves no page URL is requested twice when the link integrity step also runs. */
test("WithLinkIntegrity_NoUrlRequestedTwice", async () => {
  const handler = fakeSite(site({
    [`${ORIGIN}/one`]: () => answer(page("A complete page title for the first page", DESCRIPTION, `${ORIGIN}/one`)),
    [`${ORIGIN}/two`]: () => answer(page("A complete page title for the second page", DESCRIPTION, `${ORIGIN}/two`)),
    [`${ORIGIN}/sitemap.xml`]: () => answer(sitemap([`${ORIGIN}/one`, `${ORIGIN}/two`]), "application/xml"),
  }));

  await auditPages(`${ORIGIN}/`, {
    fetch: handler.fetchImpl,
    resolveHost: PUBLIC_RESOLVER,
    checkMarkdown: false,
    pages: { source: "sitemap", maxPages: 2 },
  });

  assert.equal(new Set(handler.requests).size, handler.requests.length, handler.requests.join("\n"));
});

/** Proves the single-page readable report is unchanged by the multi-page work. */
test("auditSiteToText_Unchanged", async () => {
  const handler = fakeSite(site());

  const result = await import("../src/audit.js").then(({ auditSite }) =>
    auditSite(`${ORIGIN}/`, { fetch: handler.fetchImpl, resolveHost: PUBLIC_RESOLVER, checkLinks: false }));

  const expected = [
    `SEO audit ${ORIGIN}/: ${result.report.score}/100 (${result.report.passed ? "passed" : "failed"})`,
    ...result.report.findings.map((finding) => finding.toString()),
    "Resources:",
    ...result.resources.map(
      (resource) => `  ${resource.path} -> ${resource.statusCode}${resource.contentType ? ` (${resource.contentType})` : ""}`,
    ),
    "",
  ].join("\n");

  assert.equal(result.toText(), expected);
});

/** Proves auditPages checks concurrency before maxUrls and still validates both, so the first invalid option wins. */
test("ValidationOrder_ConcurrencyBeforeMaxUrls", async () => {
  const list = { source: "list", urls: [`${ORIGIN}/`] };
  await assert.rejects(
    () => auditPages(`${ORIGIN}/`, { resolveHost: PUBLIC_RESOLVER, pages: list, concurrency: 0, maxUrls: -1 }),
    /concurrency must be a whole number from 1 to 16/,
  );
  await assert.rejects(
    () => auditPages(`${ORIGIN}/`, { resolveHost: PUBLIC_RESOLVER, pages: list, concurrency: 4, maxUrls: -1 }),
    /maxUrls must be a whole number that is 0 or more/,
  );
});
