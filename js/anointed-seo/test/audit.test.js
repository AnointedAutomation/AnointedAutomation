// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { test } from "node:test";
import assert from "node:assert/strict";
import { auditSite } from "../src/audit.js";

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
  const result = await auditSite("https://example.com/", { fetch: stubFetch(completeSite) });

  assert.equal(result.report.passed, true);
  assert.equal(result.report.score, 100);
  assert.ok(result.resources.some((resource) => resource.path === "/sitemap.xml" && resource.found));
  assert.ok(result.resources.some((resource) => resource.path === "/openai.json" && resource.found));
});

test("missing files are reported and an unreachable page is an error", async () => {
  const result = await auditSite("https://example.com/", {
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
  const result = await auditSite("https://example.com/", { fetch: async () => new Response("down", { status: 503 }) });

  assert.equal(result.report.passed, false);
  assert.ok(result.report.findings.some((finding) => finding.code === "audit.page.unreachable"));
});

test("invalid sitemap and JSON-LD are reported with severity", async () => {
  const result = await auditSite("https://example.com/", {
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
  const result = await auditSite("https://example.com/", {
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
  const result = await auditSite("https://example.com/", {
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
  const result = await auditSite("https://example.com/", { fetch: stubFetch({}) });
  const text = result.toText();
  const json = JSON.parse(result.toJson());

  assert.match(text, /SEO audit https:\/\/example\.com\//);
  assert.match(text, /audit\.page\.unreachable/);
  assert.equal(json.score, result.report.score);
  assert.ok(json.findings.some((finding) => finding.code === "audit.page.unreachable"));
});

test("an SPA catch-all answer is a soft 404, not an agent file", async () => {
  const page = '<!DOCTYPE html><html><head><title>App</title></head><body><div id="root"></div></body></html>';
  const result = await auditSite("https://example.com/", {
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

test("a relative URL is rejected", async () => {
  await assert.rejects(() => auditSite("/pricing", { fetch: stubFetch({}) }), TypeError);
});
