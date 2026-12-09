// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { test } from "node:test";
import assert from "node:assert/strict";
import { mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";
import { auditRepository } from "../src/repository.js";
import { SeoSeverity } from "../src/severity.js";

const page =
  '<html lang="en"><head><title>Example pricing, documentation and API reference</title>' +
  '<meta name="description" content="Pricing, documentation and the API reference for Example, with guides, limits and worked examples.">' +
  '<link rel="canonical" href="https://example.com/"><meta name="robots" content="index,follow">' +
  '<meta property="og:title" content="Example"><meta property="og:description" content="Pricing and docs.">' +
  '<meta property="og:url" content="https://example.com/"><meta property="og:type" content="website">' +
  '<meta property="og:image" content="https://example.com/og.png"><meta name="twitter:card" content="summary">' +
  '<link rel="alternate" hreflang="en" href="https://example.com/"></head><body>' +
  '<script type="application/ld+json">{"@context":"https://schema.org","@type":"WebSite","name":"Example"}</script>' +
  "</body></html>";

function pageFor(path) {
  return page.replaceAll("https://example.com/", `https://example.com${path}`);
}

function tempRepo() {
  const root = mkdtempSync(join(tmpdir(), "anointed-seo-repo-"));
  const write = (relativePath, content) => {
    const full = join(root, relativePath);
    mkdirSync(dirname(full), { recursive: true });
    writeFileSync(full, content);
  };
  return { root, write, cleanup: () => rmSync(root, { recursive: true, force: true }) };
}

test("it maps routes from every supported convention", () => {
  const repo = tempRepo();
  try {
    repo.write("app/(marketing)/pricing/page.tsx", "export default function Page() { return null; }");
    repo.write("app/blog/[slug]/page.tsx", "export default function Page() { return null; }");
    repo.write("app/api/health/route.ts", "export function GET() { return new Response('ok'); }");
    repo.write("pages/about.tsx", "export default function Page() { return null; }");
    repo.write("pages/api/contact.ts", "export default function handler() {}");
    repo.write("pages/team.vue", "<template><div /></template>");
    repo.write("src/routes/docs/+page.svelte", "<h1>Docs</h1>");
    repo.write("src/pages/guides/[slug].astro", "<h1>Guide</h1>");
    repo.write("src/App.tsx", '<Routes><Route path="/checkout" element={<Checkout />} /></Routes>');
    repo.write("src/routes.ts", "export const routes = [{ path: '/faq', element: null }];");
    repo.write("public/index.html", page);
    repo.write("public/robots.txt", "User-agent: *\nAllow: /\nSitemap: https://example.com/sitemap.xml\nUser-agent: GPTBot\nDisallow: /\n");
    repo.write("public/sitemap.xml", '<?xml version="1.0"?><sitemapindex xmlns="http://www.sitemaps.org/schemas/sitemap/0.9"><sitemap><loc>https://example.com/sitemap-pages.xml</loc></sitemap></sitemapindex>');
    repo.write("public/sitemap-pages.xml", '<?xml version="1.0"?><urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9"><url><loc>https://example.com/</loc></url><url><loc>https://example.com/pricing</loc></url><url><loc>https://example.com/about</loc></url><url><loc>https://example.com/docs</loc></url><url><loc>https://example.com/checkout</loc></url><url><loc>https://example.com/faq</loc></url></urlset>');
    repo.write("public/llms.txt", "# Example\n\n> Pricing and docs.\n");
    repo.write("public/llms.json", '{"title":"Example"}');
    repo.write("public/openai.json", '{"products":[]}');

    const result = auditRepository(repo.root);

    assert.ok(result.endpoints.some((endpoint) => endpoint.path === "/" && endpoint.framework === "html"));
    assert.ok(result.endpoints.some((endpoint) => endpoint.path === "/pricing" && endpoint.framework === "next-app"));
    assert.ok(result.endpoints.some((endpoint) => endpoint.path === "/blog/:slug"));
    assert.ok(result.endpoints.some((endpoint) => endpoint.path === "/api/health" && endpoint.kind === "api"));
    assert.ok(result.endpoints.some((endpoint) => endpoint.path === "/about" && endpoint.framework === "next-pages"));
    assert.ok(result.endpoints.some((endpoint) => endpoint.path === "/api/contact" && endpoint.kind === "api"));
    assert.ok(result.endpoints.some((endpoint) => endpoint.path === "/team" && endpoint.framework === "nuxt"));
    assert.ok(result.endpoints.some((endpoint) => endpoint.path === "/docs" && endpoint.framework === "sveltekit"));
    assert.ok(result.endpoints.some((endpoint) => endpoint.path === "/guides/:slug" && endpoint.framework === "astro"));
    assert.ok(result.endpoints.some((endpoint) => endpoint.path === "/checkout" && endpoint.framework === "router-config"));
    assert.ok(result.endpoints.some((endpoint) => endpoint.path === "/faq" && endpoint.framework === "router-config"));

    assert.equal(result.report.findings.length, 1);
    assert.equal(result.report.findings[0].code, "sitemap.route.missing");
    assert.equal(result.report.findings[0].page, "/team");
    assert.equal(result.report.passed, true);
    assert.equal(result.report.score, 92);
  } finally {
    repo.cleanup();
  }
});

test("it maps Vite, React Router, TanStack and Remix routes", () => {
  const repo = tempRepo();
  try {
    repo.write("apps/web/vite.config.ts", "export default {};");
    repo.write("apps/web/index.html", pageFor("/"));
    repo.write("apps/web/about/index.html", pageFor("/about"));
    repo.write("apps/web/public/contact.html", pageFor("/contact.html"));
    repo.write("apps/plain/package.json", '{"devDependencies":{"vite":"^7.0.0"}}');
    repo.write("apps/plain/index.html", pageFor("/"));
    repo.write("apps/plain/docs/index.html", pageFor("/docs"));
    repo.write("src/router/index.tsx", "createBrowserRouter([{ path: '/dashboard', element: null }, { path: 'settings', element: null }]);");
    repo.write("src/App.tsx", "const icon = { path: '/not-a-route' }; export default function App() { return null; }");
    repo.write("src/routes/posts.$postId.tsx", "export const Route = createFileRoute('/posts/$postId')({ component: Post });");
    repo.write("app/routes/account.tsx", "export default function Account() { return null; }");
    repo.write("app/routes/help.$topic.tsx", "export default function Help() { return null; }");

    const result = auditRepository(repo.root);

    assert.ok(result.endpoints.some((endpoint) => endpoint.path === "/" && endpoint.framework === "vite"));
    assert.ok(result.endpoints.some((endpoint) => endpoint.path === "/about" && endpoint.framework === "vite"));
    assert.ok(result.endpoints.some((endpoint) => endpoint.path === "/contact.html" && endpoint.framework === "vite"));
    assert.ok(result.endpoints.some((endpoint) => endpoint.path === "/docs" && endpoint.framework === "vite"));
    assert.ok(result.endpoints.some((endpoint) => endpoint.path === "/dashboard" && endpoint.framework === "router-config"));
    assert.ok(result.endpoints.some((endpoint) => endpoint.path === "/settings" && endpoint.framework === "router-config"));
    assert.ok(result.endpoints.some((endpoint) => endpoint.path === "/posts/:postId" && endpoint.framework === "router-config"));
    assert.ok(!result.endpoints.some((endpoint) => endpoint.path === "/not-a-route"));
    assert.ok(result.endpoints.some((endpoint) => endpoint.path === "/account" && endpoint.framework === "remix"));
    assert.ok(result.endpoints.some((endpoint) => endpoint.path === "/help/:topic" && endpoint.framework === "remix"));
  } finally {
    repo.cleanup();
  }
});

test("the JSON output lists the endpoints and resources", () => {
  const repo = tempRepo();
  try {
    repo.write("app/page.tsx", "export default function Page() { return null; }");
    repo.write("public/robots.txt", "User-agent: *\n");

    const result = auditRepository(repo.root);
    const report = JSON.parse(result.toJson());

    assert.equal(report.root, repo.root);
    assert.equal(report.endpoints.length, 1);
    assert.equal(report.endpoints[0].path, "/");
    assert.ok(report.resources.some((resource) => resource.path === "/robots.txt" && resource.found));
    assert.ok(report.findings.some((finding) => finding.code === "repository.sitemap.missing"));
  } finally {
    repo.cleanup();
  }
});

test("missing agent files are reported without failing the audit", () => {
  const repo = tempRepo();
  try {
    repo.write("pages/index.tsx", "export default function Page() { return null; }");

    const result = auditRepository(repo.root);

    assert.ok(result.report.findings.some((finding) => finding.code === "repository.robots.missing"));
    assert.ok(result.report.findings.some((finding) => finding.code === "repository.sitemap.missing"));
    assert.ok(result.report.findings.some((finding) => finding.code === "repository.llms.missing"));
    assert.ok(result.report.findings.some((finding) => finding.code === "repository.llms-json.missing"));
    assert.ok(result.report.findings.some((finding) => finding.code === "repository.feed.missing"));
    assert.equal(result.report.passed, true);
  } finally {
    repo.cleanup();
  }
});

test("a top-level JSON-LD array is valid", () => {
  const repo = tempRepo();
  try {
    repo.write(
      "public/index.html",
      '<html><head><title>Example</title></head><body><script type="application/ld+json">[{"@context":"https://schema.org","@type":"Organization","name":"Example"},{"@context":"https://schema.org","@type":"WebSite","name":"Example"}]</script></body></html>',
    );

    const result = auditRepository(repo.root);

    assert.ok(!result.report.findings.some((finding) => finding.code === "jsonld.block.invalid"));
  } finally {
    repo.cleanup();
  }
});

test("an invalid sitemap and JSON-LD are errors", () => {
  const repo = tempRepo();
  try {
    repo.write("public/index.html", '<html><head><title>Example</title></head><body><script type="application/ld+json">{not json}</script></body></html>');
    repo.write("public/sitemap.xml", "not xml");

    const result = auditRepository(repo.root);

    assert.ok(result.report.findings.some((finding) => finding.code === "sitemap.invalid" && finding.severity === SeoSeverity.Error));
    assert.ok(result.report.findings.some((finding) => finding.code === "jsonld.block.invalid" && finding.severity === SeoSeverity.Error));
    assert.equal(result.report.passed, false);
  } finally {
    repo.cleanup();
  }
});

function denied(path) {
  const error = new Error(`EACCES: permission denied, open '${path}'`);
  error.code = "EACCES";
  return error;
}

test("a directory the scan cannot read is reported instead of skipped", () => {
  const repo = tempRepo();
  const locked = join(repo.root, "locked");
  try {
    repo.write("pages/index.tsx", "export default function Page() { return null; }");
    mkdirSync(locked);
    const reader = {
      readFileSync,
      readdirSync(path, options) {
        if (path === locked) {
          throw denied(path);
        }
        return readdirSync(path, options);
      },
    };

    const result = auditRepository(repo.root, { reader });

    const finding = result.report.findings.find((entry) => entry.code === "repository.scan.unreadable");
    assert.ok(finding, "the unreadable directory is reported");
    assert.equal(finding.severity, SeoSeverity.Warning);
    assert.ok(finding.message.includes(locked));
    assert.ok(finding.message.includes("EACCES"));
    assert.equal(result.report.passed, true);
  } finally {
    repo.cleanup();
  }
});

test("files the route scanner cannot read are reported instead of skipped", () => {
  const repo = tempRepo();
  const router = join(repo.root, "src/routes.ts");
  const manifest = join(repo.root, "apps/web/package.json");
  try {
    repo.write("pages/index.tsx", "export default function Page() { return null; }");
    repo.write("src/routes.ts", "export const routes = [{ path: '/faq' }];");
    repo.write("apps/web/package.json", '{"devDependencies":{"vite":"^7.0.0"}}');
    const reader = {
      readdirSync,
      readFileSync(path, encoding) {
        if (path === router || path === manifest) {
          throw denied(path);
        }
        return readFileSync(path, encoding);
      },
    };

    const result = auditRepository(repo.root, { reader });

    const findings = result.report.findings.filter((entry) => entry.code === "repository.routes.unreadable");
    assert.equal(findings.length, 2);
    assert.ok(findings.every((entry) => entry.severity === SeoSeverity.Warning));
    assert.ok(findings.every((entry) => entry.message.includes("EACCES")));
    assert.ok(findings.some((entry) => entry.message.includes("src/routes.ts")));
    assert.ok(findings.some((entry) => entry.message.includes("apps/web/package.json")));
    assert.ok(!result.endpoints.some((endpoint) => endpoint.path === "/faq"));
    assert.equal(result.report.passed, true);
  } finally {
    repo.cleanup();
  }
});

test("a reader without the file system functions is rejected", () => {
  const repo = tempRepo();
  try {
    assert.throws(() => auditRepository(repo.root, { reader: {} }), TypeError);
  } finally {
    repo.cleanup();
  }
});

test("a missing directory is rejected", () => {
  assert.throws(() => auditRepository("/definitely/not/here-" + process.pid), TypeError);
  assert.throws(() => auditRepository(" "), TypeError);
});
