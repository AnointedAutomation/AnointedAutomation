// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { test } from "node:test";
import assert from "node:assert/strict";
import { auditSite } from "../src/audit.js";

const PUBLIC_ADDRESSES = ["93.184.216.34"];

function audit(url, options = {}) {
  return auditSite(url, { resolveHost: async () => PUBLIC_ADDRESSES, ...options });
}

function stubFetch(pages) {
  return async (url, init = {}) => {
    const accept = init.headers?.accept;
    const key = accept ? `${url} ${accept}` : url;
    const answer = pages[key] ?? pages[url];
    if (!answer) {
      return new Response("not found", { status: 404, headers: { "content-type": "text/plain" } });
    }
    return new Response(answer.body, {
      status: answer.status ?? 200,
      headers: {
        "content-type": answer.contentType ?? "text/html",
        ...(answer.vary ? { vary: answer.vary } : {}),
      },
    });
  };
}

function cappedResponse(counter) {
  let sent = 0;
  const stream = new ReadableStream({
    pull(controller) {
      if (sent >= 1024) {
        controller.close();
        return;
      }
      const size = Math.min(16, 1024 - sent);
      sent += size;
      counter.pulled += size;
      controller.enqueue(new Uint8Array(size).fill(120));
    },
  });
  return new Response(stream, { headers: { "content-type": "text/plain" } });
}

const completeSite = {
  "https://example.com/": {
    body: `<html lang="en"><head><title>Example pricing, documentation and API reference</title><meta name="description" content="Pricing, documentation and the API reference for Example, with guides, limits and worked examples."><link rel="canonical" href="https://example.com/"><meta name="robots" content="index,follow"><meta property="og:title" content="Example"><meta property="og:description" content="Pricing and docs."><meta property="og:url" content="https://example.com/"><meta property="og:type" content="website"><meta property="og:image" content="https://example.com/og.png"><meta name="twitter:card" content="summary"><link rel="alternate" hreflang="en" href="https://example.com/"></head><body><script type="application/ld+json">{"@context":"https://schema.org","@type":"WebSite","name":"Example"}</script></body></html>`,
    contentType: "text/html",
  },
  "https://example.com/robots.txt": {
    body: "User-agent: *\nAllow: /\nSitemap: https://example.com/sitemap.xml\nUser-agent: GPTBot\nDisallow: /\n",
    contentType: "text/plain",
  },
  "https://example.com/sitemap.xml": {
    body: `<?xml version="1.0" encoding="UTF-8"?><urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9"><url><loc>https://example.com/</loc></url></urlset>`,
    contentType: "application/xml",
  },
  "https://example.com/llms.txt": { body: "# Example\n\n> Pricing and docs.\n", contentType: "text/plain" },
  "https://example.com/llms.json": { body: '{"title":"Example"}', contentType: "application/json" },
  "https://example.com/openai.json": { body: '{"products":[]}', contentType: "application/json" },
  "https://example.com/ text/markdown": { body: "# Example\n", contentType: "text/markdown; charset=utf-8", vary: "Accept" },
};

test("a complete site passes with a perfect score and records the resources", async () => {
  const result = await audit("https://example.com/", { fetch: stubFetch(completeSite) });

  assert.equal(result.report.passed, true);
  assert.equal(result.report.score, 100);
  assert.ok(result.resources.some((resource) => resource.path === "/sitemap.xml" && resource.found));
  assert.ok(result.resources.some((resource) => resource.path === "/openai.json" && resource.found));
});

test("missing files are reported and an unreachable page is an error", async () => {
  const result = await audit("https://example.com/", {
    fetch: stubFetch({ "https://example.com/": { body: "<html><head></head></html>" } }),
  });

  assert.equal(result.report.passed, false);
  assert.ok(result.report.findings.some((finding) => finding.code === "jsonld.missing"));
  assert.ok(result.report.findings.some((finding) => finding.code === "audit.robots.missing"));
  assert.ok(result.report.findings.some((finding) => finding.code === "audit.sitemap.missing"));
  assert.ok(result.report.findings.some((finding) => finding.code === "feed.missing"));
  assert.ok(result.report.findings.some((finding) => finding.code === "markdown.negotiation.missing"));
});

test("an unreachable page stops the checks and is a single error", async () => {
  const result = await audit("https://example.com/", { fetch: async () => new Response("down", { status: 503 }) });

  assert.equal(result.report.passed, false);
  assert.ok(result.report.findings.some((finding) => finding.code === "audit.page.unreachable"));
});

test("invalid sitemap and JSON-LD are reported with severity", async () => {
  const result = await audit("https://example.com/", {
    fetch: stubFetch({
      "https://example.com/": {
        body: '<html><head><title>Example</title></head><body><script type="application/ld+json">{not json}</script></body></html>',
      },
      "https://example.com/sitemap.xml": { body: "<not-a-sitemap/>", contentType: "text/plain" },
    }),
  });

  assert.ok(result.report.findings.some((finding) => finding.code === "sitemap.root.invalid" && finding.severity === "error"));
  assert.ok(result.report.findings.some((finding) => finding.code === "jsonld.block.invalid" && finding.severity === "error"));
});

test("prefixed but malformed files fail, and any catalogued bot counts as policy", async () => {
  const result = await audit("https://example.com/", {
    fetch: stubFetch({
      "https://example.com/": {
        body: '<html><head><title>Example</title></head><body><script type="application/ld+json">{"@context":"https://schema.org","@type":"WebSite"}</script></body></html>',
      },
      "https://example.com/robots.txt": {
        body: "User-agent: OAI-SearchBot\nAllow: /\nSitemap: https://example.com/sitemap.xml\n",
        contentType: "text/plain",
      },
      "https://example.com/sitemap.xml": {
        body: '<?xml version="1.0"?><urlset><url><loc>https://example.com/</loc></url>',
        contentType: "application/xml",
      },
      "https://example.com/llms.txt": { body: "# Example\n", contentType: "text/plain" },
      "https://example.com/llms.json": { body: '{"title":', contentType: "application/json" },
    }),
  });

  assert.ok(result.report.findings.some((finding) => finding.code === "sitemap.invalid" && finding.severity === "error"));
  assert.ok(result.report.findings.some((finding) => finding.code === "llms.json.invalid" && finding.severity === "warning"));
  assert.ok(!result.report.findings.some((finding) => finding.code === "robots.ai-policy.missing"));
});

test("the scored audit reads X-Robots-Tag from the page response", async () => {
  const result = await audit("https://example.com/", {
    fetch: async (url, init = {}) => {
      if (url === "https://example.com/" && !init.headers?.accept) {
        return new Response("<html><head><title>Example</title></head></html>", {
          headers: { "content-type": "text/html", "x-robots-tag": "noindex, nofollow" },
        });
      }
      return new Response("not found", { status: 404 });
    },
  });

  assert.ok(result.report.findings.some((finding) => finding.code === "meta.xrobots.noindex" && finding.severity === "info"));
  assert.ok(result.report.findings.some((finding) => finding.code === "meta.xrobots.nofollow" && finding.severity === "warning"));
});

test("text and JSON output carry the score and the findings", async () => {
  const result = await audit("https://example.com/", { fetch: stubFetch({}) });
  const text = result.toText();
  const json = JSON.parse(result.toJson());

  assert.match(text, /SEO audit https:\/\/example\.com\//);
  assert.match(text, /audit\.page\.unreachable/);
  assert.equal(json.score, result.report.score);
  assert.ok(json.findings.some((finding) => finding.code === "audit.page.unreachable"));
});

test("an SPA catch-all answer is a soft 404, not an agent file", async () => {
  const page = '<!DOCTYPE html><html><head><title>App</title></head><body><div id="root"></div></body></html>';
  const result = await audit("https://example.com/", {
    fetch: stubFetch({
      "https://example.com/": { body: "<html><head><title>Example</title></head></html>" },
      "https://example.com/robots.txt": { body: page, contentType: "text/html" },
      "https://example.com/sitemap.xml": {
        body: "<html><head><title>App</title></head></html>",
        contentType: "text/plain",
      },
      "https://example.com/llms.txt": { body: "<!doctype html><html></html>", contentType: "application/octet-stream" },
      "https://example.com/llms.json": { body: "<html></html>", contentType: "text/html" },
    }),
  });

  assert.ok(result.report.findings.some((finding) => finding.code === "audit.robots.soft-404" && finding.severity === "warning"));
  assert.ok(result.report.findings.some((finding) => finding.code === "audit.sitemap.soft-404" && finding.severity === "warning"));
  assert.ok(result.report.findings.some((finding) => finding.code === "audit.llms.soft-404" && finding.severity === "info"));
  assert.ok(result.report.findings.some((finding) => finding.code === "audit.llms-json.soft-404" && finding.severity === "info"));
  assert.ok(!result.report.findings.some((finding) => finding.code === "audit.robots.missing"));
  assert.ok(!result.report.findings.some((finding) => finding.code === "robots.ai-policy.missing"));
  assert.ok(!result.report.findings.some((finding) => finding.code === "sitemap.root.invalid"));
  assert.ok(!result.report.findings.some((finding) => finding.code === "llms.title.missing"));
  assert.ok(!result.report.findings.some((finding) => finding.code === "llms.json.invalid"));
});

/**
 * Proves a 403 on robots.txt is an unreadable file that names its status, not a missing file: a WAF or permission wall
 * says nothing about whether the policy exists, so the audit must not claim it is absent.
 */
test("a 403 on robots.txt is unavailable with its status, not missing", async () => {
  const result = await audit("https://example.com/", {
    fetch: stubFetch({
      "https://example.com/": { body: "<html><head><title>Example</title></head></html>" },
      "https://example.com/robots.txt": { body: "denied", status: 403, contentType: "text/html" },
    }),
  });

  const finding = result.report.findings.find((entry) => entry.code === "audit.robots.unavailable");
  assert.ok(finding);
  assert.equal(finding.severity, "warning");
  assert.match(finding.message, /robots\.txt could not be read \(HTTP 403\)/);
  assert.ok(!result.report.findings.some((entry) => entry.code === "audit.robots.missing"));
  assert.ok(!result.report.findings.some((entry) => entry.code === "audit.robots.soft-404"));
  assert.ok(result.resources.some((resource) => resource.path === "/robots.txt" && resource.statusCode === 403));
});

/**
 * Proves a rate-limited 429 sitemap answer is unavailable with its status, not missing, so a caller knows to retry
 * instead of adding a sitemap that is already deployed.
 */
test("a 429 on sitemap.xml is unavailable with its status, not missing", async () => {
  const result = await audit("https://example.com/", {
    fetch: stubFetch({
      "https://example.com/": { body: "<html><head><title>Example</title></head></html>" },
      "https://example.com/sitemap.xml": { body: "slow down", status: 429, contentType: "text/plain" },
    }),
  });

  const finding = result.report.findings.find((entry) => entry.code === "audit.sitemap.unavailable");
  assert.ok(finding);
  assert.match(finding.message, /sitemap\.xml could not be read \(HTTP 429\)/);
  assert.ok(!result.report.findings.some((entry) => entry.code === "audit.sitemap.missing"));
});

/**
 * Proves a 5xx answer to both llms files is unavailable for each, with the server error named, and never reported as
 * missing, so a server fault does not send the user looking for files that already exist.
 */
test("a 500 on llms.txt and llms.json is unavailable, not missing", async () => {
  const result = await audit("https://example.com/", {
    fetch: stubFetch({
      "https://example.com/": { body: "<html><head><title>Example</title></head></html>" },
      "https://example.com/llms.txt": { body: "boom", status: 500, contentType: "text/plain" },
      "https://example.com/llms.json": { body: "boom", status: 500, contentType: "text/plain" },
    }),
  });

  const llms = result.report.findings.find((entry) => entry.code === "audit.llms.unavailable");
  const llmsJson = result.report.findings.find((entry) => entry.code === "audit.llms-json.unavailable");
  assert.ok(llms);
  assert.ok(llmsJson);
  assert.equal(llms.severity, "info");
  assert.match(llms.message, /llms\.txt could not be read \(HTTP 500\)/);
  assert.match(llmsJson.message, /llms\.json could not be read \(HTTP 500\)/);
  assert.ok(!result.report.findings.some((entry) => /\.missing$/.test(entry.code) && entry.code.startsWith("audit.llms")));
});

/**
 * Proves only 404 and 410 mean missing: a 404 robots.txt and a 410 sitemap.xml keep their missing findings and gain no
 * unavailable finding, so the two answers stay distinguishable.
 */
test("404 and 410 still mean missing", async () => {
  const result = await audit("https://example.com/", {
    fetch: stubFetch({
      "https://example.com/": { body: "<html><head><title>Example</title></head></html>" },
      "https://example.com/sitemap.xml": { body: "gone", status: 410, contentType: "text/plain" },
    }),
  });

  assert.ok(result.report.findings.some((entry) => entry.code === "audit.robots.missing"));
  assert.ok(result.report.findings.some((entry) => entry.code === "audit.sitemap.missing"));
  assert.ok(!result.report.findings.some((entry) => entry.code.endsWith(".unavailable")));
});

test("a relative URL is rejected", async () => {
  await assert.rejects(() => audit("/pricing", { fetch: stubFetch({}) }), TypeError);
});

const PRIVATE_TARGETS = [
  "http://127.0.0.1/",
  "http://10.1.2.3/",
  "http://172.16.9.9/",
  "http://192.168.0.10/",
  "http://169.254.169.254/latest/meta-data/",
  "http://[::1]/",
  "http://[fd00::1]/",
  "http://[fe80::1]/",
  "http://[::ffff:192.168.0.1]/",
  "http://[64:ff9b::7f00:1]/",
  "http://[2002:7f00:1::]/",
  "http://[::7f00:1]/",
  "http://localhost/",
  "http://metadata.google.internal/",
];

for (const target of PRIVATE_TARGETS) {
  test(`a private target is blocked before any request: ${target}`, async () => {
    const requested = [];
    const result = await audit(target, {
      fetch: async (url) => {
        requested.push(url);
        return new Response("ok");
      },
    });

    assert.deepEqual(requested, []);
    assert.ok(result.report.findings.some((finding) => finding.code === "audit.fetch.blocked" && finding.severity === "error"));
  });
}

/**
 * Proves a page whose host does not resolve ends the audit with one audit.page.unreachable finding naming the DNS
 * failure, and that no file is requested or reported as a refused private address.
 */
test("an unresolvable host is one DNS finding and stops the audit", async () => {
  const requested = [];
  const result = await audit("https://nonexistent.invalid/", {
    fetch: async (url) => {
      requested.push(url);
      return new Response("ok");
    },
    resolveHost: async () => {
      const error = new Error("getaddrinfo ENOTFOUND nonexistent.invalid");
      error.code = "ENOTFOUND";
      throw error;
    },
  });

  assert.deepEqual(requested, []);
  assert.equal(result.report.findings.length, 1);
  assert.equal(result.report.findings[0].code, "audit.page.unreachable");
  assert.equal(result.report.findings[0].message, "DNS lookup failed for nonexistent.invalid (ENOTFOUND)");
  assert.equal(result.resources.length, 1);
});

test("a host name that resolves to a private address is blocked", async () => {
  const requested = [];
  const result = await audit("https://internal.example/", {
    fetch: async (url) => {
      requested.push(url);
      return new Response("ok");
    },
    resolveHost: async () => ["10.0.0.7"],
  });

  assert.deepEqual(requested, []);
  assert.ok(result.report.findings.some((finding) => finding.code === "audit.fetch.blocked"));
});

/**
 * Proves a name that resolves to a private address is still an audit.fetch.blocked refusal, so the DNS fix does not
 * relabel a refused private address as a resolution failure.
 */
test("a private answer is a blocked refusal, not a DNS failure", async () => {
  const result = await audit("https://internal.example/", {
    fetch: async () => new Response("ok"),
    resolveHost: async () => ["10.0.0.7"],
  });

  assertPrivateAddressBlocked(result);
});

test("a redirect to a loopback host is blocked before that host is requested", async () => {
  const requested = [];
  const fetch = async (url) => {
    requested.push(url);
    if (url === "https://example.com/") {
      return new Response(null, {
        status: 302,
        headers: { location: "http://169.254.169.254/latest/meta-data/" },
      });
    }
    return new Response("not found", { status: 404 });
  };

  const result = await audit("https://example.com/", { fetch });

  assert.ok(!requested.some((url) => url.includes("169.254.169.254")));
  assertPrivateAddressBlocked(result);
});

/** Proves that a private address is blocked from being fetched, with standard assertions. */
function assertPrivateAddressBlocked(result) {
  assert.ok(result.report.findings.some((finding) => finding.code === "audit.fetch.blocked"));
  assert.ok(!result.report.findings.some((finding) => finding.code === "audit.page.unreachable"));
}

test("a redirect loop ends at the configured limit", async () => {
  let requests = 0;
  const fetch = async () => {
    requests += 1;
    return new Response(null, { status: 302, headers: { location: "https://example.com/again" } });
  };

  const result = await audit("https://example.com/", { fetch, maxRedirects: 2 });

  assert.ok(result.report.findings.some((finding) => finding.code === "audit.page.unreachable"));
  assert.ok(requests <= 24);
});

test("bodies are read only up to their byte limits", async () => {
  const page = { pulled: 0 };
  const robots = { pulled: 0 };
  const fetch = async (url, init = {}) => {
    if (url === "https://example.com/" && !init.headers?.accept) {
      return cappedResponse(page);
    }
    if (url === "https://example.com/robots.txt") {
      return cappedResponse(robots);
    }
    return new Response("not found", { status: 404 });
  };

  await audit("https://example.com/", { fetch, maxPageBytes: 40, maxFileBytes: 24 });

  assert.ok(page.pulled <= 40 + 32, `page pulled ${page.pulled} bytes`);
  assert.ok(robots.pulled <= 24 + 32, `robots pulled ${robots.pulled} bytes`);
  assert.ok(page.pulled < 1024);
  assert.ok(robots.pulled < 1024);
});

test("allowPrivateHosts lets a local target through", async () => {
  const requested = [];
  const result = await audit("http://127.0.0.1:3000/", {
    fetch: async (url) => {
      requested.push(url);
      return new Response("not found", { status: 404 });
    },
    allowPrivateHosts: true,
  });

  assert.ok(requested.includes("http://127.0.0.1:3000/"));
  assert.ok(!result.report.findings.some((finding) => finding.code === "audit.fetch.blocked"));
});

/**
 * Proves the DNS finding names the resolver's own code, so a temporary failure (EAI_AGAIN) reads differently from a
 * name that does not exist (ENOTFOUND).
 */
test("a DNS failure names the resolver's code", async () => {
  const result = await auditSite("https://example.com/", {
    resolveHost: async () => {
      const error = new Error("getaddrinfo EAI_AGAIN example.com");
      error.code = "EAI_AGAIN";
      throw error;
    },
    fetch: async () => new Response("ok"),
  });

  const finding = result.report.findings.find((entry) => entry.code === "audit.page.unreachable");
  assert.ok(finding);
  assert.match(finding.message, /EAI_AGAIN/);
});

test("a failed request is reported with the error message instead of an empty answer", async () => {
  const fetch = async (url) => {
    if (url === "https://example.com/") {
      return new Response("<html><head><title>x</title></head></html>", { status: 200, headers: { "content-type": "text/html" } });
    }
    throw new Error("socket hang up");
  };

  const result = await audit("https://example.com/", { fetch });

  const failed = result.report.findings.filter((entry) => entry.code === "audit.fetch.failed");
  assert.ok(failed.length > 0);
  assert.ok(failed.every((entry) => entry.message.includes("socket hang up")));
});

test("an unreachable page names the transport error", async () => {
  const result = await audit("https://example.com/", {
    fetch: async () => {
      throw new Error("connect ECONNREFUSED");
    },
  });

  const finding = result.report.findings.find((entry) => entry.code === "audit.page.unreachable");
  assert.ok(finding);
  assert.match(finding.message, /ECONNREFUSED/);
});

test("a body that cannot be read is reported with the error message", async () => {
  const fetch = async () => {
    const stream = new ReadableStream({
      pull() {
        throw new Error("stream reset");
      },
    });
    return new Response(stream, { status: 200, headers: { "content-type": "text/html" } });
  };

  const result = await audit("https://example.com/", { fetch });

  const finding = result.report.findings.find((entry) => entry.code === "audit.page.unreachable");
  assert.ok(finding);
  assert.match(finding.message, /stream reset/);
});

/** Proves auditSite checks maxUrls before concurrency, so the first invalid option wins and both stay distinct. */
test("ValidationOrder_MaxUrlsBeforeConcurrency", async () => {
  await assert.rejects(
    () => audit("https://example.com/", { maxUrls: -1, concurrency: 0 }),
    /maxUrls must be a whole number that is 0 or more/,
  );
  await assert.rejects(
    () => audit("https://example.com/", { maxUrls: 50, concurrency: 0 }),
    /concurrency must be a whole number from 1 to 16/,
  );
});
