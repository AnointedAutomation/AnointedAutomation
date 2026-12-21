// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { test } from "node:test";
import assert from "node:assert/strict";
import { resetLogger, setLogger } from "../src/log.js";
import {
  HARD_PAGE_CEILING,
  createGuardedFetcher,
  planCrawl,
  readSitemapUrls,
} from "../src/crawling.js";

const PUBLIC_RESOLVER = async () => ["93.184.216.34"];

function buildFetcher(fetchImpl, overrides = {}) {
  return createGuardedFetcher({
    maxBytes: 100_000,
    maxRedirects: 5,
    timeoutMs: 1_000,
    allowPrivateHosts: false,
    userAgent: "anointed-seo-tests",
    resolveHost: PUBLIC_RESOLVER,
    fetchImpl,
    ...overrides,
  });
}

function fakeFetch(routes) {
  const requests = [];
  const fetchImpl = async (url, init) => {
    requests.push(url);
    const route = routes[url];
    if (!route) {
      return new Response("", { status: 404, headers: { "content-type": "text/plain" } });
    }
    return route(init);
  };
  return { fetchImpl, requests };
}

/** Proves a failed fetch writes one warning that names the URL and carries the thrown error. */
test("GetAsync_FetchFailure_WritesOneWarningNamingTheUrl", async () => {
  const lines = [];
  setLogger((level, id, message, cause) => lines.push({ level, id, message, cause }));
  try {
    const failure = new Error("socket hang up");
    const fetcher = buildFetcher(async () => {
      throw failure;
    });

    const answer = await fetcher.get("https://example.com/page");

    assert.match(answer.error, /socket hang up/);
    assert.equal(lines.length, 1);
    assert.equal(lines[0].level, "warning");
    assert.match(lines[0].message, /https:\/\/example\.com\/page/);
    assert.equal(lines[0].cause, failure);
  } finally {
    resetLogger();
  }
});

/** Proves a loopback target is refused before any request is made, so the guard costs no traffic. */
test("GetAsync_LoopbackTarget_BlockedWithZeroRequests", async () => {
  const handler = fakeFetch({});
  const fetcher = buildFetcher(handler.fetchImpl);

  const answer = await fetcher.get("http://127.0.0.1/");

  assert.equal(answer.blocked, "http://127.0.0.1/");
  assert.equal(handler.requests.length, 0);
});

/** Proves a five megabyte body is read only to the cap and is flagged as truncated. */
test("GetAsync_FiveMegabyteBody_ReadOnlyToCap", async () => {
  const body = "x".repeat(5 * 1024 * 1024);
  const handler = fakeFetch({
    "https://example.com/big": () =>
      new Response(body, { status: 200, headers: { "content-type": "text/plain" } }),
  });
  const fetcher = buildFetcher(handler.fetchImpl, { maxBytes: 100_000 });

  const answer = await fetcher.get("https://example.com/big");

  assert.equal(answer.body.length, 100_000);
  assert.equal(answer.truncated, true);
});

/** Proves a redirect loop stops at the redirect cap after cap plus one real requests. */
test("GetAsync_RedirectLoop_StopsAtMaxRedirects", async () => {
  const handler = fakeFetch({
    "https://example.com/loop": () =>
      new Response("", { status: 302, headers: { location: "https://example.com/loop" } }),
  });
  const fetcher = buildFetcher(handler.fetchImpl, { maxRedirects: 3 });

  const answer = await fetcher.get("https://example.com/loop");

  assert.match(answer.error, /More than 3 redirects were followed/);
  assert.equal(handler.requests.length, 4);
});

/** Proves a redirect to a private address is refused at that hop and never requested. */
test("GetAsync_RedirectToPrivateHost_Blocked", async () => {
  const handler = fakeFetch({
    "https://example.com/": () =>
      new Response("", { status: 302, headers: { location: "http://127.0.0.1/private" } }),
  });
  const fetcher = buildFetcher(handler.fetchImpl);

  const answer = await fetcher.get("https://example.com/");

  assert.equal(answer.blocked, "http://127.0.0.1/private");
  assert.equal(handler.requests.length, 1);
});

/** Proves the many-URL fetch never has more requests in flight than the option allows. */
test("GetManyAsync_ConcurrencyNeverExceedsOption", async () => {
  let inFlight = 0;
  let maxInFlight = 0;
  const handler = fakeFetch(
    Object.fromEntries(
      Array.from({ length: 20 }, (_, index) => [
        `https://example.com/page${index}`,
        async () => {
          inFlight += 1;
          maxInFlight = Math.max(maxInFlight, inFlight);
          await new Promise((resolve) => setTimeout(resolve, 10));
          inFlight -= 1;
          return new Response("ok", { status: 200, headers: { "content-type": "text/plain" } });
        },
      ]),
    ),
  );
  const fetcher = buildFetcher(handler.fetchImpl);

  const answers = await fetcher.getMany(
    Array.from({ length: 20 }, (_, index) => `https://example.com/page${index}`),
    4,
  );

  assert.equal(answers.length, 20);
  assert.ok(maxInFlight <= 4, `at most 4 requests may be in flight, saw ${maxInFlight}`);
});

/** Proves the many-URL fetch returns its answers in the order the URLs were given. */
test("GetManyAsync_ResultsInInputOrder", async () => {
  const urls = [
    "https://example.com/first",
    "https://example.com/second",
    "https://example.com/third",
  ];
  const handler = fakeFetch(
    Object.fromEntries(
      urls.map((url, index) => [
        url,
        async () => {
          await new Promise((resolve) => setTimeout(resolve, (3 - index) * 10));
          return new Response("ok", { status: 200, headers: { "content-type": "text/plain" } });
        },
      ]),
    ),
  );
  const fetcher = buildFetcher(handler.fetchImpl);

  const answers = await fetcher.getMany(urls, 3);

  assert.deepEqual(
    answers.map((answer) => answer.body),
    ["ok", "ok", "ok"],
  );
  assert.deepEqual(handler.requests.slice().sort(), urls.slice().sort());
});

/** Proves a concurrency of zero is refused instead of being clamped to one. */
test("GetManyAsync_ConcurrencyZero_Throws", async () => {
  const fetcher = buildFetcher(fakeFetch({}).fetchImpl);

  await assert.rejects(() => fetcher.getMany(["https://example.com/"], 0), RangeError);
});

/** Proves the cache key holds the byte cap, so a small link-check cap never hands its cut body to a later caller. */
test("GetOnce_SecondCallerWithLargerCap_ReadsItsOwnBody", async () => {
  const body = "x".repeat(5_000);
  const handler = fakeFetch({
    "https://example.com/page": () =>
      new Response(body, { status: 200, headers: { "content-type": "text/plain" } }),
  });
  const fetcher = buildFetcher(handler.fetchImpl, { maxBytes: 5_000 });

  const small = await fetcher.getOnce("https://example.com/page", null, 1_000);
  const whole = await fetcher.getOnce("https://example.com/page");

  assert.equal(small.body.length, 1_000);
  assert.equal(whole.body.length, 5_000);
  assert.equal(handler.requests.length, 2);
});

/** Proves a failed request is not kept, so the next caller of that URL gets a real attempt. */
test("GetOnce_FailedRequest_IsNotCached", async () => {
  let attempts = 0;
  const fetcher = buildFetcher(async () => {
    attempts += 1;
    if (attempts === 1) {
      throw new Error("the connection was refused");
    }
    return new Response("ok", { status: 200, headers: { "content-type": "text/plain" } });
  });

  const first = await fetcher.getOnce("https://example.com/flaky");
  const second = await fetcher.getOnce("https://example.com/flaky");

  assert.match(first.error, /the connection was refused/);
  assert.equal(second.statusCode, 200);
  assert.equal(second.body, "ok");
  assert.equal(attempts, 2);
});

/** Proves a byte cap of zero is refused when the fetcher is built, not silently replaced. */
test("GuardedFetchOptions_ZeroMaxBytes_Throws", () => {
  assert.throws(
    () =>
      createGuardedFetcher({
        maxBytes: 0,
        maxRedirects: 5,
        timeoutMs: 1_000,
        allowPrivateHosts: false,
        userAgent: "anointed-seo-tests",
        resolveHost: PUBLIC_RESOLVER,
        fetchImpl: async () => new Response(""),
      }),
    RangeError,
  );
});

/** Proves the guard keeps its single implementation: a private host name is refused before any lookup. */
test("IsBlocked_PrivateName_RefusedWithoutLookup", async () => {
  let lookups = 0;
  const fetcher = buildFetcher(fakeFetch({}).fetchImpl, {
    resolveHost: async () => {
      lookups += 1;
      return ["93.184.216.34"];
    },
  });

  const answer = await fetcher.isBlocked("http://metadata.internal/");

  assert.notEqual(answer, null);
  assert.equal(lookups, 0);
});

/** Proves the reader keeps document order, trims each value and drops a duplicate after its first place. */
test("ReadUrls_DocumentOrder", () => {
  const xml =
    '<?xml version="1.0" encoding="UTF-8"?><urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">' +
    "<url><loc> https://example.com/one </loc></url>" +
    "<url><loc>https://example.com/two</loc></url>" +
    "<url><loc>https://example.com/one</loc></url>" +
    "</urlset>";

  assert.deepEqual(readSitemapUrls(xml), ["https://example.com/one", "https://example.com/two"]);
});

/** Proves a sitemap index returns its child sitemap URLs instead of page URLs. */
test("ReadUrls_SitemapIndex_ReturnsChildSitemaps", () => {
  const xml =
    '<?xml version="1.0" encoding="UTF-8"?><sitemapindex xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">' +
    "<sitemap><loc>https://example.com/sitemap-1.xml</loc></sitemap>" +
    "<sitemap><loc>https://example.com/sitemap-2.xml</loc></sitemap>" +
    "</sitemapindex>";

  assert.deepEqual(readSitemapUrls(xml), [
    "https://example.com/sitemap-1.xml",
    "https://example.com/sitemap-2.xml",
  ]);
});

/** Proves a malformed document is refused instead of being read as empty. */
test("ReadUrls_Malformed_Throws", () => {
  assert.throws(
    () => readSitemapUrls("<urlset><url><loc>https://example.com/one</loc></url>"),
    TypeError,
  );
});

/** Proves a URL on another origin is kept out of the plan and reported instead. */
test("Plan_ForeignHosts_Excluded", () => {
  const plan = planCrawl(
    "https://example.com/",
    ["https://example.com/one", "https://other.example/two", "https://example.com/three"],
    25,
  );

  assert.deepEqual(plan.urls, ["https://example.com/one", "https://example.com/three"]);
  assert.deepEqual(plan.foreignHostUrls, ["https://other.example/two"]);
  assert.equal(plan.skippedByCap, 0);
});

/** Proves a repeated URL is planned once, at its first position. */
test("Plan_Duplicates_RemovedKeepingFirst", () => {
  const plan = planCrawl(
    "https://example.com/",
    ["https://example.com/one", "https://example.com/two", "https://example.com/one"],
    25,
  );

  assert.deepEqual(plan.urls, ["https://example.com/one", "https://example.com/two"]);
  assert.equal(plan.skippedByCap, 0);
});

/** Proves the page cap keeps the first URLs in order and counts the rest as skipped. */
test("Plan_SixtyUrlsCap25_Returns25AndSkipped35", () => {
  const candidates = Array.from({ length: 60 }, (_, index) => `https://example.com/page${index}`);

  const plan = planCrawl("https://example.com/", candidates, 25);

  assert.equal(plan.urls.length, 25);
  assert.equal(plan.urls[0], "https://example.com/page0");
  assert.equal(plan.urls[24], "https://example.com/page24");
  assert.equal(plan.skippedByCap, 35);
});

/** Proves a page cap above the hard ceiling is refused instead of being clamped. */
test("Plan_MaxPages501_Throws", () => {
  assert.equal(HARD_PAGE_CEILING, 500);
  assert.throws(
    () => planCrawl("https://example.com/", ["https://example.com/one"], 501),
    RangeError,
  );
});
