// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import { gunzipSync } from "node:zlib";
import {
  buildSitemapIndex,
  ChangeFrequency,
  escapeXml,
  isoDate,
  SitemapAgentResources,
  SitemapAlternate,
  SitemapBuilder,
  SitemapImage,
  SitemapNews,
  SitemapUrl,
  SitemapVideo,
} from "../src/sitemap.js";
import { SeoSeverity } from "../src/severity.js";

test("renders the urlset shape and escapes text", () => {
  const builder = new SitemapBuilder();
  const url = new SitemapUrl("https://shop.example/lamp?a=1&b=2", new Date("2026-12-05T09:30:00Z"));
  url.changeFrequency = ChangeFrequency.Daily;
  url.priority = 0.8;
  builder.add(url);

  const [xml] = builder.build();

  assert.ok(xml.startsWith('<?xml version="1.0" encoding="UTF-8"?>\n'));
  assert.ok(xml.includes('<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9"'));
  assert.ok(xml.includes('xmlns:image="http://www.google.com/schemas/sitemap-image/1.1"'));
  assert.ok(xml.includes('xmlns:video="http://www.google.com/schemas/sitemap-video/1.1"'));
  assert.ok(xml.includes('xmlns:news="http://www.google.com/schemas/sitemap-news/0.9"'));
  assert.ok(xml.includes('xmlns:xhtml="http://www.w3.org/1999/xhtml"'));
  assert.ok(xml.includes("<loc>https://shop.example/lamp?a=1&amp;b=2</loc>"));
  assert.ok(xml.includes("<lastmod>2026-12-05T09:30:00Z</lastmod>"));
  assert.ok(xml.includes("<changefreq>daily</changefreq>"));
  assert.ok(xml.includes("<priority>0.8</priority>"));
  assert.ok(xml.endsWith("</urlset>\n"));
});

test("renders image, video, news and hreflang extensions", () => {
  const url = new SitemapUrl("https://news.example/story");
  const image = new SitemapImage("https://news.example/story.jpg");
  image.title = "Story photo";
  url.images.push(image);
  const video = new SitemapVideo("https://news.example/story-thumb.jpg", "Story", "A story about the shop.");
  video.contentLoc = "https://cdn.example/story.mp4";
  video.durationSeconds = 120;
  video.publicationDate = new Date("2026-12-05T08:00:00Z");
  url.videos.push(video);
  url.news = new SitemapNews("Anointed News", "en", new Date("2026-12-05T08:00:00Z"), "The shop opens");
  url.alternates.push(new SitemapAlternate("es-MX", "https://news.example/es/story"));

  const builder = new SitemapBuilder();
  builder.add(url);
  const [xml] = builder.build();

  assert.ok(xml.includes("<image:loc>https://news.example/story.jpg</image:loc>"));
  assert.ok(xml.includes("<image:title>Story photo</image:title>"));
  assert.ok(xml.includes("<video:content_loc>https://cdn.example/story.mp4</video:content_loc>"));
  assert.ok(xml.includes("<video:duration>120</video:duration>"));
  assert.ok(xml.includes("<video:publication_date>2026-12-05T08:00:00Z</video:publication_date>"));
  assert.ok(xml.includes("<news:name>Anointed News</news:name>"));
  assert.ok(xml.includes("<news:language>en</news:language>"));
  assert.ok(xml.includes("<news:title>The shop opens</news:title>"));
  assert.ok(xml.includes('<xhtml:link rel="alternate" hreflang="es-MX" href="https://news.example/es/story" />'));
});

test("splits at the URL budget", () => {
  const builder = new SitemapBuilder({ maxUrlsPerSitemap: 2 });
  for (let index = 0; index < 5; index += 1) {
    builder.add(new SitemapUrl(`https://shop.example/page-${index}`));
  }

  const documents = builder.build();

  assert.equal(documents.length, 3);
  assert.equal((documents[0].match(/<url>/g) || []).length, 2);
  assert.equal((documents[1].match(/<url>/g) || []).length, 2);
  assert.equal((documents[2].match(/<url>/g) || []).length, 1);
  for (const document of documents) {
    assert.ok(document.startsWith("<?xml version="));
    assert.ok(document.endsWith("</urlset>\n"));
  }
});

test("splits at the byte budget", () => {
  const longSegment = "a".repeat(200);
  const builder = new SitemapBuilder({ maxUrlsPerSitemap: 50000, maxBytesPerSitemap: 700 });
  for (let index = 0; index < 4; index += 1) {
    builder.add(new SitemapUrl(`https://shop.example/${longSegment}-${index}`));
  }

  const documents = builder.build();

  assert.ok(documents.length > 1, "A 700 byte budget cannot hold four 200 character URLs.");
  const total = documents.reduce((sum, document) => sum + (document.match(/<url>/g) || []).length, 0);
  assert.equal(total, 4);
});

test("gzipped documents round-trip", () => {
  const builder = new SitemapBuilder();
  builder.add(new SitemapUrl("https://shop.example/one"));
  builder.add(new SitemapUrl("https://shop.example/two"));

  const plain = builder.build();
  const gzipped = builder.buildGzipped();

  assert.equal(gzipped.length, plain.length);
  plain.forEach((document, index) => {
    assert.equal(gunzipSync(gzipped[index]).toString("utf8"), document);
  });
});

test("validation reports absolute, priority and video problems and build refuses them", () => {
  const relative = new SitemapUrl("/relative-page");
  const badPriority = new SitemapUrl("https://shop.example/priority");
  badPriority.priority = 1.5;
  const badVideo = new SitemapUrl("https://shop.example/video");
  badVideo.videos.push(new SitemapVideo("https://shop.example/thumb.jpg", "Video", "A video without a source."));

  const builder = new SitemapBuilder();
  builder.add(relative);
  builder.add(badPriority);
  builder.add(badVideo);

  const report = builder.validate();

  assert.equal(report.passed, false);
  assert.ok(report.findings.some((finding) => finding.code === "sitemap.url.not_absolute"));
  assert.ok(report.findings.some((finding) => finding.code === "sitemap.priority.range"));
  assert.ok(report.findings.some((finding) => finding.code === "sitemap.video.source"));
  assert.throws(() => builder.build(), /validation errors/);
});

test("an empty sitemap renders one document with a warning", () => {
  const builder = new SitemapBuilder();

  const report = builder.validate();
  const documents = builder.build();

  assert.equal(documents.length, 1);
  assert.ok(documents[0].includes("<urlset"));
  assert.ok(report.findings.some((finding) => finding.code === "sitemap.empty" && finding.severity === SeoSeverity.Warning));
});

test("every enabled agent resource is listed automatically", () => {
  const resources = new SitemapAgentResources("https://shop.example");
  resources.markdownPages.push("/pricing");
  resources.feeds.push("https://cdn.example/products.jsonl");
  resources.mcpUrl = "https://shop.example/mcp";
  resources.apiDocsUrl = "https://shop.example/docs/api";
  resources.lastModified = new Date("2026-12-05T09:30:00Z");

  const builder = new SitemapBuilder();
  builder.add(new SitemapUrl("https://shop.example/"));
  builder.addAgentResources(resources);
  const [xml] = builder.build();

  assert.ok(xml.includes("<loc>https://shop.example/llms.txt</loc>"));
  assert.ok(xml.includes("<loc>https://shop.example/llms-full.txt</loc>"));
  assert.ok(xml.includes("<loc>https://shop.example/llms.json</loc>"));
  assert.ok(xml.includes("<loc>https://shop.example/pricing.md</loc>"));
  assert.ok(xml.includes("<loc>https://cdn.example/products.jsonl</loc>"));
  assert.ok(xml.includes("<loc>https://shop.example/mcp</loc>"));
  assert.ok(xml.includes("<loc>https://shop.example/docs/api</loc>"));
  assert.ok(xml.includes("<lastmod>2026-12-05T09:30:00Z</lastmod>"));
});

test("a split set builds its index automatically and one document needs none", () => {
  const builder = new SitemapBuilder({ maxUrlsPerSitemap: 2 });
  for (let index = 0; index < 3; index += 1) {
    builder.add(new SitemapUrl(`https://shop.example/page-${index}`));
  }

  const set = builder.buildSite((index) => `https://shop.example/sitemap-${index + 1}.xml`, new Date("2026-12-05T09:30:00Z"));

  assert.equal(set.documents.length, 2);
  assert.ok(set.index.includes("<loc>https://shop.example/sitemap-1.xml</loc>"));
  assert.ok(set.index.includes("<loc>https://shop.example/sitemap-2.xml</loc>"));

  const single = new SitemapBuilder();
  single.add(new SitemapUrl("https://shop.example/one"));
  const one = single.buildSite((index) => `https://shop.example/sitemap-${index + 1}.xml`);
  assert.equal(one.documents.length, 1);
  assert.equal(one.index, null);
});

test("a news sitemap enforces 1,000 URLs and the 48-hour window", () => {
  const now = new Date("2026-12-05T09:30:00Z");
  const builder = new SitemapBuilder({ maxUrlsPerSitemap: 50000 });
  for (let index = 0; index < 1001; index += 1) {
    const url = new SitemapUrl(`https://news.example/story-${index}`);
    url.news = new SitemapNews("Anointed News", "en", new Date(now.getTime() - 60 * 60 * 1000), `Story ${index}`);
    builder.add(url);
  }
  const stale = new SitemapUrl("https://news.example/old");
  stale.news = new SitemapNews("Anointed News", "en", new Date(now.getTime() - 49 * 60 * 60 * 1000), "Old story");
  builder.add(stale);

  const report = builder.validate(now);

  assert.ok(report.findings.some((finding) => finding.code === "sitemap.news.tooMany" && finding.severity === "error"));
  assert.ok(report.findings.some((finding) => finding.code === "sitemap.news.stale" && finding.severity === "warning"));
});

test("splits at the real 50,000 URL limit", () => {
  const builder = new SitemapBuilder();
  for (let index = 0; index < 50001; index += 1) {
    builder.add(new SitemapUrl(`https://shop.example/page-${index}`));
  }

  const documents = builder.build();

  assert.equal(documents.length, 2);
  assert.equal((documents[0].match(/<url>/g) || []).length, 50000);
  assert.equal((documents[1].match(/<url>/g) || []).length, 1);
});

test("builds a sitemap index and rejects a relative location", () => {
  const xml = buildSitemapIndex(
    ["https://shop.example/sitemap-1.xml", "https://shop.example/sitemap-2.xml"],
    new Date("2026-12-05T09:30:00Z"),
  );

  assert.ok(xml.startsWith('<?xml version="1.0" encoding="UTF-8"?>\n'));
  assert.ok(xml.includes('<sitemapindex xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">'));
  assert.ok(xml.includes("<loc>https://shop.example/sitemap-1.xml</loc>"));
  assert.ok(xml.includes("<loc>https://shop.example/sitemap-2.xml</loc>"));
  assert.ok(xml.includes("<lastmod>2026-12-05T09:30:00Z</lastmod>"));
  assert.ok(xml.endsWith("</sitemapindex>\n"));
  assert.throws(() => buildSitemapIndex(["/sitemap-1.xml"]), TypeError);
  assert.throws(() => buildSitemapIndex([]), TypeError);
});

test("models reject bad input and helpers escape text", () => {
  assert.throws(() => new SitemapUrl(" "), TypeError);
  assert.throws(() => new SitemapImage(""), TypeError);
  assert.throws(() => new SitemapVideo("https://shop.example/a.jpg", "", "Description"), TypeError);
  assert.throws(() => new SitemapNews("", "en", new Date(), "Title"), TypeError);
  assert.throws(() => new SitemapAlternate("es", ""), TypeError);
  assert.throws(() => new SitemapBuilder({ maxUrlsPerSitemap: 0 }), RangeError);
  assert.throws(() => new SitemapBuilder({ maxBytesPerSitemap: 10 }), RangeError);
  assert.throws(() => new SitemapBuilder().add({ loc: "https://shop.example" }), TypeError);

  assert.equal(escapeXml("a & b <c> \"d\" 'e'"), "a &amp; b &lt;c&gt; &quot;d&quot; &apos;e&apos;");
  assert.equal(escapeXml(null), "");
  assert.equal(isoDate(new Date("2026-12-05T09:30:00Z")), "2026-12-05T09:30:00Z");
});
