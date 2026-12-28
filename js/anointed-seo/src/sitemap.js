// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { gzipSync } from "node:zlib";
import { SeoFinding, SeoReport, SeoSeverity } from "./severity.js";
import { isAbsoluteHttpUrl as isHttpUrl } from "./url.js";

/**
 * Change frequency values, matching AnointedAutomation.SEO.Sitemaps.ChangeFrequency. "none" means the entry does not
 * say and the element is omitted.
 */
export const ChangeFrequency = Object.freeze({
  None: "none",
  Always: "always",
  Hourly: "hourly",
  Daily: "daily",
  Weekly: "weekly",
  Monthly: "monthly",
  Yearly: "yearly",
  Never: "never",
});

const FREQUENCY_TOKENS = new Set([
  ChangeFrequency.Always,
  ChangeFrequency.Hourly,
  ChangeFrequency.Daily,
  ChangeFrequency.Weekly,
  ChangeFrequency.Monthly,
  ChangeFrequency.Yearly,
  ChangeFrequency.Never,
]);

const URLSET_OPEN =
  '<?xml version="1.0" encoding="UTF-8"?>\n' +
  '<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9"\n' +
  '        xmlns:image="http://www.google.com/schemas/sitemap-image/1.1"\n' +
  '        xmlns:video="http://www.google.com/schemas/sitemap-video/1.1"\n' +
  '        xmlns:news="http://www.google.com/schemas/sitemap-news/0.9"\n' +
  '        xmlns:xhtml="http://www.w3.org/1999/xhtml">\n';

const URLSET_CLOSE = "</urlset>\n";

/** One image of a URL entry (the image sitemap extension). */
export class SitemapImage {
  /** @param {string} loc Absolute image URL. */
  constructor(loc) {
    this.loc = requireText(loc, "image loc");
    this.title = undefined;
    this.caption = undefined;
    this.geoLocation = undefined;
    this.license = undefined;
  }
}

/** One video of a URL entry (the video sitemap extension). */
export class SitemapVideo {
  /**
   * @param {string} thumbnailLoc Absolute thumbnail URL.
   * @param {string} title Video title.
   * @param {string} description Video description.
   */
  constructor(thumbnailLoc, title, description) {
    this.thumbnailLoc = requireText(thumbnailLoc, "video thumbnail loc");
    this.title = requireText(title, "video title");
    this.description = requireText(description, "video description");
    this.contentLoc = undefined;
    this.playerLoc = undefined;
    this.durationSeconds = undefined;
    this.publicationDate = undefined;
  }
}

/** One news entry of a URL entry (the news sitemap extension, for articles from the last 48 hours). */
export class SitemapNews {
  /**
   * @param {string} publicationName Publication name.
   * @param {string} language Publication language tag, for example "en".
   * @param {Date|string} publicationDate Publication date.
   * @param {string} title Article title.
   */
  constructor(publicationName, language, publicationDate, title) {
    this.name = requireText(publicationName, "news publication name");
    this.language = requireText(language, "news language");
    this.publicationDate = toDate(publicationDate, "news publication date");
    this.title = requireText(title, "news title");
  }
}

/** One hreflang alternate of a URL entry (the xhtml extension). */
export class SitemapAlternate {
  /**
   * @param {string} hreflang Language and region tag, for example "es-MX" or "x-default".
   * @param {string} href Absolute URL of the alternate.
   */
  constructor(hreflang, href) {
    this.hreflang = requireText(hreflang, "alternate hreflang");
    this.href = requireText(href, "alternate href");
  }
}

/** One <url> entry: the page URL plus the optional sitemap.org fields and extensions. */
export class SitemapUrl {
  /**
   * @param {string} loc Absolute page URL.
   * @param {Date|string} [lastModified] When the page last changed, when known.
   */
  constructor(loc, lastModified) {
    this.loc = requireText(loc, "sitemap loc");
    this.lastModified = lastModified === undefined ? undefined : toDate(lastModified, "lastModified");
    this.changeFrequency = ChangeFrequency.None;
    this.priority = undefined;
    this.images = [];
    this.videos = [];
    this.alternates = [];
    this.news = undefined;
  }
}

/** The news sitemap extension allows at most 1,000 URLs in one sitemap. */
export const NEWS_MAX_URLS = 1000;

/** The news sitemap extension covers articles published in the last 48 hours. */
export const NEWS_WINDOW_MS = 48 * 60 * 60 * 1000;

/**
 * The agent-facing resources a site publishes. Pass one to SitemapBuilder.addAgentResources() so every enabled part of
 * the kit is listed in sitemap.xml automatically, wherever the resource lives (the owner requirement on #692).
 */
export class SitemapAgentResources {
  /**
   * @param {string} origin Absolute site origin, for example "https://example.com".
   */
  constructor(origin) {
    if (!isHttpUrl(origin)) {
      throw new TypeError("Agent resources need an absolute http or https origin.");
    }
    this.origin = origin.replace(/\/$/, "");
    this.llmsTxt = true;
    this.llmsFullTxt = true;
    this.llmsJson = true;
    this.markdownPages = [];
    this.feeds = [];
    this.mcpUrl = undefined;
    this.apiDocsUrl = undefined;
    this.lastModified = undefined;
  }

  /** The absolute URLs this configuration adds, in a stable order. */
  urls() {
    const urls = [];
    if (this.llmsTxt) {
      urls.push(`${this.origin}/llms.txt`);
    }
    if (this.llmsFullTxt) {
      urls.push(`${this.origin}/llms-full.txt`);
    }
    if (this.llmsJson) {
      urls.push(`${this.origin}/llms.json`);
    }
    for (const page of this.markdownPages) {
      const absolute = absoluteFrom(this.origin, page);
      urls.push(absolute.toLowerCase().endsWith(".md") ? absolute : `${absolute}.md`);
    }
    for (const feed of this.feeds) {
      urls.push(absoluteFrom(this.origin, feed));
    }
    if (this.mcpUrl) {
      urls.push(this.mcpUrl);
    }
    if (this.apiDocsUrl) {
      urls.push(this.apiDocsUrl);
    }
    return [...new Set(urls)];
  }
}

/**
 * Builds sitemaps.org XML from a page list. Output follows the protocol: the urlset namespaces, UTF-8 XML
 * declaration, escaped text, ISO 8601 lastmod and a priority between 0.0 and 1.0. Documents are split into a sitemap
 * index at the configured URL count (50,000 by default) or byte size (50 MB by default), so a test can use a small budget.
 */
export class SitemapBuilder {
  /**
   * @param {object} [options]
   * @param {number} [options.maxUrlsPerSitemap] Maximum entries in one document; defaults to 50000.
   * @param {number} [options.maxBytesPerSitemap] Maximum uncompressed bytes in one document; defaults to 50 MB.
   */
  constructor(options = {}) {
    const maxUrls = options.maxUrlsPerSitemap === undefined ? 50000 : options.maxUrlsPerSitemap;
    const maxBytes = options.maxBytesPerSitemap === undefined ? 52428800 : options.maxBytesPerSitemap;
    if (!Number.isInteger(maxUrls) || maxUrls < 1) {
      throw new RangeError("A sitemap needs at least one URL slot.");
    }
    if (!Number.isFinite(maxBytes) || maxBytes < 128) {
      throw new RangeError("A sitemap needs a positive byte budget.");
    }
    this.maxUrlsPerSitemap = maxUrls;
    this.maxBytesPerSitemap = maxBytes;
    this.urls = [];
  }

  /** Adds one entry. */
  add(url) {
    if (!(url instanceof SitemapUrl)) {
      throw new TypeError("add() takes a SitemapUrl.");
    }
    this.urls.push(url);
    return this;
  }

  get count() {
    return this.urls.length;
  }

  /**
   * Adds every enabled agent-facing resource (llms files, Markdown page versions, product feeds, MCP and API docs).
   *
   * @param {SitemapAgentResources} resources The site's agent resources.
   * @returns {SitemapBuilder}
   */
  addAgentResources(resources) {
    if (!(resources instanceof SitemapAgentResources)) {
      throw new TypeError("addAgentResources() takes SitemapAgentResources.");
    }
    for (const loc of resources.urls()) {
      const entry = new SitemapUrl(loc, resources.lastModified);
      this.add(entry);
    }
    return this;
  }

  /**
   * Checks every entry: a relative or non-http loc, a duplicated loc, a priority outside 0.0-1.0, a relative image,
   * video, alternate or license URL, an empty sitemap, and the news extension limits (1,000 URLs and 48 hours).
   *
   * @param {Date} [now] The current time, for the news window; defaults to the clock.
   * @returns {SeoReport}
   */
  validate(now = new Date()) {
    const report = new SeoReport();
    if (this.urls.length === 0) {
      report.add(new SeoFinding("sitemap.empty", SeoSeverity.Warning, "The sitemap has no URLs."));
    }

    const seen = new Set();
    let newsCount = 0;
    for (const url of this.urls) {
      newsCount = this.validateUrl(url, now, report, seen, newsCount);
    }

    if (newsCount > NEWS_MAX_URLS) {
      report.add(new SeoFinding("sitemap.news.tooMany", SeoSeverity.Error, `A news sitemap allows at most ${NEWS_MAX_URLS} URLs; this one has ${newsCount}.`));
    }

    return report;
  }

  /**
   * Validates one sitemap URL entry and reports findings.
   * @param {SitemapUrl} url
   * @param {Date} now
   * @param {SeoReport} report
   * @param {Set<string>} seen
   * @param {number} newsCount
   * @returns {number} updated newsCount
   */
  validateUrl(url, now, report, seen, newsCount) {
    const page = url.loc;

    if (!isHttpUrl(url.loc)) {
      report.add(new SeoFinding("sitemap.url.not_absolute", SeoSeverity.Error, "A loc must be an absolute http or https URL.", page));
    }
    if (seen.has(url.loc)) {
      report.add(new SeoFinding("sitemap.url.duplicate", SeoSeverity.Warning, "The same loc is listed more than once.", page));
    } else {
      seen.add(url.loc);
    }
    if (typeof url.priority === "number" && (url.priority < 0 || url.priority > 1)) {
      report.add(new SeoFinding("sitemap.priority.range", SeoSeverity.Error, "Priority must be between 0.0 and 1.0.", page));
    }
    if (url.lastModified && url.lastModified.getUTCFullYear() < 1900) {
      report.add(new SeoFinding("sitemap.lastmod.invalid", SeoSeverity.Error, "lastmod must be a real date.", page));
    }

    const urlNewsCount = this.validateNewsUrl(url, now, report, page, newsCount);

    this.validateImages(url, report, page);
    this.validateVideos(url, report, page);
    this.validateAlternates(url, report, page);

    return urlNewsCount;
  }

  /**
   * Validates news extension for a URL entry.
   * @param {SitemapUrl} url
   * @param {Date} now
   * @param {SeoReport} report
   * @param {string} page
   * @param {number} newsCount
   * @returns {number} updated newsCount
   */
  validateNewsUrl(url, now, report, page, newsCount) {
    if (url.news) {
      newsCount += 1;
      const age = now.getTime() - url.news.publicationDate.getTime();
      if (age > NEWS_WINDOW_MS) {
        report.add(new SeoFinding("sitemap.news.stale", SeoSeverity.Warning, "A news entry is older than 48 hours; Google accepts only recent articles in a news sitemap.", page));
      }
    }
    return newsCount;
  }

  /**
   * Validates images for a URL entry.
   * @param {SitemapUrl} url
   * @param {SeoReport} report
   * @param {string} page
   */
  validateImages(url, report, page) {
    for (const image of url.images) {
      if (!isHttpUrl(image.loc)) {
        report.add(new SeoFinding("sitemap.image.not_absolute", SeoSeverity.Error, "An image loc must be an absolute http or https URL.", page));
      }
      if (image.license && !isHttpUrl(image.license)) {
        report.add(new SeoFinding("sitemap.image.license", SeoSeverity.Warning, "An image license should be an absolute URL.", page));
      }
    }
  }

  /**
   * Validates videos for a URL entry.
   * @param {SitemapUrl} url
   * @param {SeoReport} report
   * @param {string} page
   */
  validateVideos(url, report, page) {
    for (const video of url.videos) {
      this.validateVideoThumbnail(video, report, page);
      this.validateVideoDuration(video, report, page);
      this.validateVideoSource(video, report, page);
    }
  }

  /**
   * Validates a video thumbnail URL.
   * @param {SitemapVideo} video
   * @param {SeoReport} report
   * @param {string} page
   */
  validateVideoThumbnail(video, report, page) {
    if (!isHttpUrl(video.thumbnailLoc)) {
      report.add(new SeoFinding("sitemap.video.thumbnail", SeoSeverity.Error, "A video thumbnail must be an absolute http or https URL.", page));
    }
  }

  /**
   * Validates a video duration.
   * @param {SitemapVideo} video
   * @param {SeoReport} report
   * @param {string} page
   */
  validateVideoDuration(video, report, page) {
    if (video.durationSeconds === undefined) {
      return;
    }
    if (video.durationSeconds < 1 || video.durationSeconds > 28800) {
      report.add(new SeoFinding("sitemap.video.duration", SeoSeverity.Error, "Video duration must be between 1 and 28800 seconds.", page));
    }
  }

  /**
   * Validates a video content loc or player loc.
   * @param {SitemapVideo} video
   * @param {SeoReport} report
   * @param {string} page
   */
  validateVideoSource(video, report, page) {
    if (!video.contentLoc && !video.playerLoc) {
      report.add(new SeoFinding("sitemap.video.source", SeoSeverity.Error, "A video needs a content loc or a player loc.", page));
    } else if (video.contentLoc && !isHttpUrl(video.contentLoc)) {
      report.add(new SeoFinding("sitemap.video.content", SeoSeverity.Error, "A video content loc must be an absolute URL.", page));
    } else if (video.playerLoc && !isHttpUrl(video.playerLoc)) {
      report.add(new SeoFinding("sitemap.video.player", SeoSeverity.Error, "A video player loc must be an absolute URL.", page));
    }
  }

  /**
   * Validates alternates for a URL entry.
   * @param {SitemapUrl} url
   * @param {SeoReport} report
   * @param {string} page
   */
  validateAlternates(url, report, page) {
    for (const alternate of url.alternates) {
      if (!isHttpUrl(alternate.href)) {
        report.add(new SeoFinding("sitemap.alternate.not_absolute", SeoSeverity.Error, "An alternate href must be an absolute http or https URL.", page));
      }
    }
  }

  /**
   * Renders the urlset documents, splitting at the URL or byte budget. A single entry larger than the byte budget still
   * gets its own document.
   *
   * @returns {string[]}
   */
  build() {
    const report = this.validate();
    if (!report.passed) {
      throw new Error(`The sitemap has validation errors: ${report.findings[0]}`);
    }

    const documents = [];
    let current = [];
    const envelopeBytes = Buffer.byteLength(URLSET_OPEN) + Buffer.byteLength(URLSET_CLOSE);
    let currentBytes = envelopeBytes;

    for (const url of this.urls) {
      const entry = renderEntry(url);
      const entryBytes = Buffer.byteLength(entry);

      if (current.length > 0 && (current.length + 1 > this.maxUrlsPerSitemap || currentBytes + entryBytes > this.maxBytesPerSitemap)) {
        documents.push(URLSET_OPEN + current.join("") + URLSET_CLOSE);
        current = [];
        currentBytes = envelopeBytes;
      }

      current.push(entry);
      currentBytes += entryBytes;
    }

    documents.push(URLSET_OPEN + current.join("") + URLSET_CLOSE);
    return documents;
  }

  /** Renders the same documents as build() and gzips each one. */
  buildGzipped() {
    return this.build().map((document) => gzipSync(Buffer.from(document, "utf8")));
  }

  /**
   * Renders the documents and, when the set needs more than one, a sitemap index that points at them. The caller names
   * each document (for example `(i) => \`https://example.com/sitemap-${i + 1}.xml\``), so the index is ready to serve.
   *
   * @param {(index: number) => string} documentUrl Absolute URL for the document at a zero-based index.
   * @param {Date|string} [lastModified] When the set last changed, when known.
   * @returns {{documents: string[], locations: string[], index: string|null}}
   */
  buildSite(documentUrl, lastModified) {
    if (typeof documentUrl !== "function") {
      throw new TypeError("buildSite() needs a function that names each sitemap document.");
    }
    const documents = this.build();
    const locations = documents.map((_, index) => {
      const location = documentUrl(index);
      if (!isHttpUrl(location)) {
        throw new TypeError("A sitemap document location must be an absolute http or https URL.");
      }
      return location;
    });
    const index = documents.length > 1 ? buildSitemapIndex(locations, lastModified) : null;
    return { documents, locations, index };
  }

  /** Renders buildSite() and gzips each document. */
  buildGzippedSite(documentUrl, lastModified) {
    const site = this.buildSite(documentUrl, lastModified);
    return {
      ...site,
      documents: site.documents.map((document) => gzipSync(Buffer.from(document, "utf8"))),
    };
  }
}

/**
 * Renders a sitemapindex that points at the documents build() produces.
 *
 * @param {string[]} locations Absolute URLs of the sitemap documents; at least one.
 * @param {Date|string} [lastModified] When the set last changed, when known.
 * @returns {string}
 */
export function buildSitemapIndex(locations, lastModified) {
  if (!Array.isArray(locations) || locations.length === 0) {
    throw new TypeError("A sitemap index needs at least one sitemap.");
  }

  const date = lastModified === undefined ? undefined : toDate(lastModified, "lastModified");
  const lines = ['<?xml version="1.0" encoding="UTF-8"?>', '<sitemapindex xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">'];

  for (const location of locations) {
    if (!isHttpUrl(location)) {
      throw new TypeError("A sitemap index location must be an absolute http or https URL.");
    }
    lines.push("  <sitemap>");
    lines.push(`    <loc>${escapeXml(location)}</loc>`);
    if (date) {
      lines.push(`    <lastmod>${isoDate(date)}</lastmod>`);
    }
    lines.push("  </sitemap>");
  }

  lines.push("</sitemapindex>");
  return lines.join("\n") + "\n";
}

/** Escapes text for XML element content and attribute values. */
export function escapeXml(value) {
  if (value === undefined || value === null) {
    return "";
  }
  return String(value)
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;")
    .replace(/'/g, "&apos;");
}

/** Renders an ISO 8601 UTC date-time for lastmod. */
export function isoDate(value) {
  return toDate(value, "date").toISOString().replace(/\.\d{3}Z$/, "Z");
}

function renderEntry(url) {
  const lines = ["  <url>", `    <loc>${escapeXml(url.loc)}</loc>`];
  pushEntryMetadata(lines, url);
  pushAlternates(lines, url.alternates);
  pushImages(lines, url.images);
  pushVideos(lines, url.videos);
  pushNews(lines, url.news);
  lines.push("  </url>");
  return lines.join("\n") + "\n";
}

function pushEntryMetadata(lines, url) {
  if (url.lastModified) {
    lines.push(`    <lastmod>${isoDate(url.lastModified)}</lastmod>`);
  }
  if (url.changeFrequency && url.changeFrequency !== ChangeFrequency.None) {
    if (!FREQUENCY_TOKENS.has(url.changeFrequency)) {
      throw new TypeError("An unknown change frequency.");
    }
    lines.push(`    <changefreq>${url.changeFrequency}</changefreq>`);
  }
  if (typeof url.priority === "number") {
    lines.push(`    <priority>${url.priority.toFixed(1)}</priority>`);
  }
}

function pushAlternates(lines, alternates) {
  for (const alternate of alternates) {
    lines.push(`    <xhtml:link rel="alternate" hreflang="${escapeXml(alternate.hreflang)}" href="${escapeXml(alternate.href)}" />`);
  }
}

function pushImages(lines, images) {
  for (const image of images) {
    lines.push("    <image:image>");
    lines.push(`      <image:loc>${escapeXml(image.loc)}</image:loc>`);
    pushOptional(lines, "image:title", image.title);
    pushOptional(lines, "image:caption", image.caption);
    pushOptional(lines, "image:geo_location", image.geoLocation);
    pushOptional(lines, "image:license", image.license);
    lines.push("    </image:image>");
  }
}

function pushVideos(lines, videos) {
  for (const video of videos) {
    lines.push("    <video:video>");
    lines.push(`      <video:thumbnail_loc>${escapeXml(video.thumbnailLoc)}</video:thumbnail_loc>`);
    lines.push(`      <video:title>${escapeXml(video.title)}</video:title>`);
    lines.push(`      <video:description>${escapeXml(video.description)}</video:description>`);
    pushOptional(lines, "video:content_loc", video.contentLoc);
    pushOptional(lines, "video:player_loc", video.playerLoc);
    if (typeof video.durationSeconds === "number") {
      lines.push(`      <video:duration>${video.durationSeconds}</video:duration>`);
    }
    if (video.publicationDate) {
      lines.push(`      <video:publication_date>${isoDate(video.publicationDate)}</video:publication_date>`);
    }
    lines.push("    </video:video>");
  }
}

function pushNews(lines, news) {
  if (!news) {
    return;
  }
  lines.push("    <news:news>");
  lines.push("      <news:publication>");
  lines.push(`        <news:name>${escapeXml(news.name)}</news:name>`);
  lines.push(`        <news:language>${escapeXml(news.language)}</news:language>`);
  lines.push("      </news:publication>");
  lines.push(`      <news:publication_date>${isoDate(news.publicationDate)}</news:publication_date>`);
  lines.push(`      <news:title>${escapeXml(news.title)}</news:title>`);
  lines.push("    </news:news>");
}

function pushOptional(lines, element, value) {
  if (value === undefined || value === null || String(value).trim() === "") {
    return;
  }
  lines.push(`      <${element}>${escapeXml(value)}</${element}>`);
}

function requireText(value, name) {
  if (typeof value !== "string" || value.trim() === "") {
    throw new TypeError(`A sitemap needs a ${name}.`);
  }
  return value;
}

function toDate(value, name) {
  const date = value instanceof Date ? value : new Date(value);
  if (Number.isNaN(date.getTime())) {
    throw new TypeError(`A sitemap needs a valid ${name}.`);
  }
  return date;
}

function absoluteFrom(origin, value) {
  if (isHttpUrl(value)) {
    return value;
  }
  if (typeof value !== "string" || value.trim() === "") {
    throw new TypeError("An agent resource needs a path or an absolute URL.");
  }
  return value.startsWith("/") ? `${origin}${value}` : `${origin}/${value}`;
}
