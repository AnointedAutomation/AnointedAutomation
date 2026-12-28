// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { SeoFinding, SeoReport, SeoSeverity, reportJson } from "./severity.js";
import { canonicalizeUrl } from "./redirects.js";

const TAG_PATTERN = /<\s*(meta|link)\b([^>]*)>/gi;
const ATTRIBUTE_PATTERN = /([A-Za-z_:][-A-Za-z0-9_:.]*)\s*=\s*(?:"([^"]*)"|'([^']*)'|([^\s"'>]+))/g;
const TITLE_PATTERN = /<title\b[^>]*>([\s\S]*?)<\/title\s*>/gi;
const HTML_LANG_PATTERN = /<html\b[^>]*\blang\s*=\s*(?:"([^"]*)"|'([^']*)')/i;
const OPEN_GRAPH_REQUIRED = ["og:title", "og:description", "og:image"];

/** Tags a head should declare only once: a second value makes what search engines and social previews read ambiguous. */
const SINGLE_VALUE_TAGS = [
  { code: "meta.description.multiple", label: "meta description", attribute: "name", key: "description" },
  { code: "meta.og.title.multiple", label: "og:title", attribute: "property", key: "og:title" },
  { code: "meta.og.description.multiple", label: "og:description", attribute: "property", key: "og:description" },
  { code: "meta.og.image.multiple", label: "og:image", attribute: "property", key: "og:image" },
  { code: "meta.twitter.card.multiple", label: "twitter:card", attribute: "name", key: "twitter:card" },
];

/**
 * One <meta> tag: the identifying attribute it uses and its content.
 */
export class MetaTag {
  /**
   * @param {string|null} name The name attribute.
   * @param {string|null} property The property attribute (Open Graph).
   * @param {string} content The content attribute.
   */
  constructor(name, property, content) {
    this.name = name;
    this.property = property;
    this.content = content ?? "";
  }
}

/**
 * One <link rel="alternate" hreflang="..."/> alternate.
 */
export class HreflangLink {
  /**
   * @param {string} hreflang The hreflang value, for example "en-US" or "x-default".
   * @param {string} href The target URL.
   */
  constructor(hreflang, href) {
    if (typeof hreflang !== "string" || hreflang.trim() === "") {
      throw new TypeError("An alternate needs an hreflang value.");
    }
    if (typeof href !== "string" || href.trim() === "") {
      throw new TypeError("An alternate needs an href.");
    }
    this.hreflang = hreflang.trim();
    this.href = href.trim();
  }
}

/**
 * The parts of a document head that search engines and agents read.
 */
export class MetaHead {
  constructor(fields) {
    this.title = fields.title;
    this.titles = fields.titles;
    this.description = fields.description;
    this.robots = fields.robots;
    this.lang = fields.lang;
    this.canonicals = fields.canonicals;
    this.tags = fields.tags;
    this.alternates = fields.alternates;
  }

  /**
   * Parses the head of an HTML document. A null or empty document yields an empty head.
   * @param {string|null} html
   * @returns {MetaHead}
   */
  static parse(html) {
    if (typeof html !== "string" || html === "") {
      return new MetaHead({ title: null, titles: [], description: null, robots: null, lang: null, canonicals: [], tags: [], alternates: [] });
    }

    const titles = collectTitles(html);
    const title = titles.length === 0 ? null : titles[0];
    const lang = parseLang(html);
    const state = { canonicals: [], tags: [], alternates: [], description: null, robots: null };

    const tagPattern = new RegExp(TAG_PATTERN.source, "gi");
    let match;
    while ((match = tagPattern.exec(html)) !== null) {
      processHeadTag(match, state);
    }

    let description = state.description;
    if (description === "") {
      description = null;
    }

    return new MetaHead({ title, titles, description, robots: state.robots, lang, canonicals: state.canonicals, tags: state.tags, alternates: state.alternates });
  }

  /** The first canonical URL, or null. */
  get canonical() {
    return this.canonicals.length === 0 ? null : this.canonicals[0];
  }

  /** True when robots asks search engines not to index the page. */
  get noIndex() {
    return this.robots !== null && /noindex/i.test(this.robots);
  }

  /**
   * Content of the first tag with this property attribute, for example "og:title".
   * @param {string} property
   * @returns {string|null}
   */
  openGraph(property) {
    if (typeof property !== "string") {
      throw new TypeError("A property name is required.");
    }
    const found = this.tags.find((tag) => tag.property && tag.property.toLowerCase() === property.toLowerCase());
    return found ? found.content : null;
  }

  /**
   * Content of the first tag named "twitter:<name>".
   * @param {string} name
   * @returns {string|null}
   */
  twitter(name) {
    if (typeof name !== "string") {
      throw new TypeError("A card name is required.");
    }
    const wanted = `twitter:${name}`.toLowerCase();
    const found = this.tags.find((tag) => tag.name && tag.name.toLowerCase() === wanted);
    return found ? found.content : null;
  }
}

/** Default thresholds: about 60 characters for a title, 155 for a description. */
export const META_DEFAULTS = Object.freeze({
  titleMaxLength: 60,
  titleMinLength: 30,
  descriptionMaxLength: 155,
  descriptionMinLength: 70,
  requireOpenGraph: true,
  requireTwitterCard: false,
});

/**
 * Checks title, description, canonical, robots, Open Graph, Twitter card and hreflang, alone or across a page set.
 */
export class MetaChecker {
  /** @param {Partial<typeof META_DEFAULTS>} [options] */
  constructor(options) {
    this.options = { ...META_DEFAULTS, ...(options || {}) };
  }

  /**
   * Checks one document. The page may be a URL string or a `{url}` descriptor.
   * @param {string|null} html
   * @param {string|{url: string}} [page]
   * @returns {SeoReport}
   */
  check(html, page) {
    return this.checkHead(MetaHead.parse(html), pageAddress(page));
  }

  /**
   * Checks a page set: each page, then duplicate titles/descriptions, hreflang self-reference and reciprocity.
   * @param {Iterable<{url: string, html: string}>} pages
   * @returns {SeoReport}
   */
  checkPages(pages) {
    if (!pages) {
      throw new TypeError("Pages are required.");
    }
    const list = Array.from(pages);
    const report = new SeoReport();
    const heads = new Map();
    const titles = new Map();
    const descriptions = new Map();

    for (const page of list) {
      if (!page || typeof page.url !== "string" || page.url.trim() === "") {
        throw new TypeError("A page needs a URL.");
      }
      const head = MetaHead.parse(page.html ?? "");
      report.addRange(this.checkHead(head, page.url));
      heads.set(normalizePage(page.url), head);
      if (head.title !== null) {
        addToGroup(titles, groupKey(head.title), page.url);
      }
      if (head.description !== null) {
        addToGroup(descriptions, groupKey(head.description), page.url);
      }
    }

    addDuplicates(report, titles, "meta.title.duplicate", "Title");
    addDuplicates(report, descriptions, "meta.description.duplicate", "Description");
    checkHreflang(report, list, heads);
    return report;
  }

  checkHead(head, page) {
    const report = new SeoReport();
    const options = this.options;

    this.checkTitle(report, head, options, page);
    this.checkDescription(report, head, options, page);

    this.checkCanonical(report, head, page);
    this.checkRobots(report, head, page);
    this.checkOpenGraph(report, head, page);
    this.checkDuplicateTags(report, head, page);

    if (head.lang === null) {
      report.add(new SeoFinding("meta.lang.missing", SeoSeverity.Warning, "The <html> element has no lang attribute.", page));
    }

    this.checkHreflangSelf(report, head, page);

    return report;
  }

  checkTitle(report, head, options, page) {
    if (head.title === null) {
      report.add(new SeoFinding("meta.title.missing", SeoSeverity.Error, "The document has no <title>.", page));
      return;
    }
    if (head.title.length > options.titleMaxLength) {
      report.add(new SeoFinding("meta.title.long", SeoSeverity.Warning, `Title is ${head.title.length} characters; search results truncate around ${options.titleMaxLength}.`, page));
      return;
    }
    if (head.title.length < options.titleMinLength) {
      report.add(new SeoFinding("meta.title.short", SeoSeverity.Warning, `Title is only ${head.title.length} characters; it says little about the page.`, page));
    }
  }

  checkDescription(report, head, options, page) {
    if (head.description === null) {
      report.add(new SeoFinding("meta.description.missing", SeoSeverity.Warning, "The document has no meta description.", page));
      return;
    }
    if (head.description.length > options.descriptionMaxLength) {
      report.add(new SeoFinding("meta.description.long", SeoSeverity.Warning, `Description is ${head.description.length} characters; snippets truncate around ${options.descriptionMaxLength}.`, page));
      return;
    }
    if (head.description.length < options.descriptionMinLength) {
      report.add(new SeoFinding("meta.description.short", SeoSeverity.Warning, `Description is only ${head.description.length} characters.`, page));
    }
  }

  checkHreflangSelf(report, head, page) {
    if (!(head.alternates.length > 0 && page)) {
      return;
    }
    const pageKey = normalizePage(page);
    let selfReferenced = false;
    for (const alternate of head.alternates) {
      if (!isValidHreflang(alternate.hreflang)) {
        report.add(new SeoFinding("meta.hreflang.invalid", SeoSeverity.Warning, `hreflang "${alternate.hreflang}" is not a language tag.`, page));
      }
      if (normalizePage(alternate.href) === pageKey) {
        selfReferenced = true;
      }
    }
    if (!selfReferenced) {
      report.add(new SeoFinding("meta.hreflang.no-self", SeoSeverity.Warning, "The hreflang set has no self-referencing entry for this page.", page));
    }
  }

  checkCanonical(report, head, page) {
    if (head.canonicals.length === 0) {
      report.add(new SeoFinding("meta.canonical.missing", SeoSeverity.Warning, "The document declares no canonical URL.", page));
      return;
    }
    if (head.canonicals.length > 1) {
      report.add(new SeoFinding("meta.canonical.conflict", SeoSeverity.Error, `The document declares ${head.canonicals.length} canonical URLs; search engines ignore all of them.`, page));
    }

    const seen = new Set();
    for (const value of head.canonicals) {
      if (!isAbsoluteUrl(value)) {
        report.add(new SeoFinding("meta.canonical.relative", SeoSeverity.Warning, `Canonical "${value}" is not an absolute URL.`, page));
      }
      const key = value.toLowerCase();
      if (seen.has(key)) {
        report.add(new SeoFinding("meta.canonical.conflict", SeoSeverity.Error, `Canonical "${value}" is declared more than once.`, page));
      }
      seen.add(key);
    }

    if (page && isAbsoluteUrl(head.canonicals[0]) && normalizePage(page) !== normalizePage(head.canonicals[0])) {
      report.add(new SeoFinding("meta.canonical.other", SeoSeverity.Info, `Canonical points at ${head.canonicals[0]}, not at this page.`, page));
    }
  }

  checkRobots(report, head, page) {
    if (head.robots === null) {
      return;
    }
    if (head.noIndex) {
      report.add(new SeoFinding("meta.robots.noindex", SeoSeverity.Info, "robots asks search engines not to index this page.", page));
    }
    if (/nofollow/i.test(head.robots)) {
      report.add(new SeoFinding("meta.robots.nofollow", SeoSeverity.Warning, "robots tells crawlers not to follow this page's links.", page));
    }
  }

  checkOpenGraph(report, head, page) {
    const missing = OPEN_GRAPH_REQUIRED.filter((property) => {
      const value = head.openGraph(property);
      return value === null || value.trim() === "";
    });
    if (missing.length > 0) {
      report.add(new SeoFinding(
        "meta.og.incomplete",
        this.options.requireOpenGraph ? SeoSeverity.Warning : SeoSeverity.Info,
        `Missing Open Graph tags: ${missing.join(", ")}.`,
        page,
      ));
    }

    const card = head.twitter("card");
    if (card === null || card.trim() === "") {
      report.add(new SeoFinding(
        "meta.twitter.missing",
        this.options.requireTwitterCard ? SeoSeverity.Warning : SeoSeverity.Info,
        "The document has no twitter:card, so shared links fall back to Open Graph.",
        page,
      ));
    }
  }

  /**
   * Reports a tag the head declares more than once. Search engines and social previews read one value, so a second one
   * makes the page's title, description or preview image a coin toss.
   */
  checkDuplicateTags(report, head, page) {
    const groups = [{ code: "meta.title.multiple", label: "<title>", values: head.titles }];
    for (const tag of SINGLE_VALUE_TAGS) {
      groups.push({ code: tag.code, label: tag.label, values: tagContents(head, tag.attribute, tag.key) });
    }

    for (const group of groups) {
      if (group.values.length < 2) {
        continue;
      }
      const distinct = new Set(group.values.map((value) => groupKey(value)));
      const detail = distinct.size > 1
        ? "with different content; only one is used, so which value wins is unpredictable."
        : "with the same content; only one is used, so remove the duplicate.";
      report.add(new SeoFinding(
        group.code,
        SeoSeverity.Warning,
        `The document declares ${group.values.length} ${group.label} tags ${detail}`,
        page,
      ));
    }
  }
}

/**
 * Checks one page with default options.
 * @param {string} html
 * @param {string|{url: string}} [page]
 * @param {Partial<typeof META_DEFAULTS>} [options]
 * @returns {SeoReport}
 */
export function checkMeta(html, page, options) {
  return new MetaChecker(options).check(html, page);
}

/**
 * Checks a page set with default options.
 * @param {Iterable<{url: string, html: string}>} pages
 * @param {Partial<typeof META_DEFAULTS>} [options]
 * @returns {SeoReport}
 */
export function checkMetaPages(pages, options) {
  return new MetaChecker(options).checkPages(pages);
}

/**
 * Renders a report as JSON: passed, score, counts and the findings.
 * @param {SeoReport} report
 * @returns {string}
 */
export function metaReportToJson(report) {
  if (!(report instanceof SeoReport)) {
    throw new TypeError("metaReportToJson() takes a SeoReport.");
  }
  return JSON.stringify(reportJson(report));
}

/**
 * Reports the X-Robots-Tag values that ask crawlers not to index or not to follow.
 * @param {string[]} tags The header values.
 * @param {string} page The page the tags came from.
 * @param {SeoReport} report The report to add findings to.
 */
export function checkXRibots(tags, page, report) {
  for (const tag of tags) {
    if (!tag || tag.trim() === "") {
      continue;
    }
    const value = tag.trim();
    const none = /(^|[,;\s])none([,;\s]|$)/i.test(value);
    if (none || /noindex/i.test(value)) {
      report.add(new SeoFinding("meta.xrobots.noindex", SeoSeverity.Info, "The X-Robots-Tag header asks search engines not to index this page.", page));
    }
    if (none || /nofollow/i.test(value)) {
      report.add(new SeoFinding("meta.xrobots.nofollow", SeoSeverity.Warning, "The X-Robots-Tag header tells crawlers not to follow this page's links.", page));
    }
  }
}

/**
 * Fetches a URL and checks the response markup, the HTTP status and the X-Robots-Tag header. The fetch function is
 * injected so tests never need the network.
 * @param {string} url
 * @param {typeof fetch} [fetchImpl]
 * @param {Partial<typeof META_DEFAULTS>} [options]
 * @returns {Promise<SeoReport>}
 */
export async function checkMetaUrl(url, fetchImpl = globalThis.fetch, options) {
  if (!isAbsoluteUrl(url)) {
    throw new TypeError("An absolute URL is required.");
  }
  if (typeof fetchImpl !== "function") {
    throw new TypeError("A fetch implementation is required.");
  }
  const response = await fetchImpl(url);
  validateResponse(response);
  const html = await response.text();
  const report = new MetaChecker(options).check(html, url);
  if (!response.ok) {
    report.add(
      new SeoFinding(
        "meta.http.status",
        SeoSeverity.Error,
        `The page answered ${response.status}${response.statusText ? ` ${response.statusText}` : ""}.`,
        url,
      ),
    );
  }
  const xRobots = getHeader(response, "x-robots-tag");
  if (xRobots) {
    checkXRibots([String(xRobots)], url, report);
  }
  return report;
}

function validateResponse(response) {
  if (!response || typeof response.text !== "function") {
    throw new TypeError("The fetch implementation must return a Response.");
  }
}

function getHeader(response, name) {
  if (!response.headers || typeof response.headers.get !== "function") {
    return null;
  }
  return response.headers.get(name);
}

function parseAttributes(text) {
  const attributes = new Map();
  const pattern = new RegExp(ATTRIBUTE_PATTERN.source, "g");
  let match;
  while ((match = pattern.exec(text)) !== null) {
    const name = match[1].toLowerCase();
    if (!attributes.has(name)) {
      attributes.set(name, match[2] ?? match[3] ?? match[4] ?? "");
    }
  }
  return attributes;
}

function hasToken(value, token) {
  return value
    .split(/[\s\t\n]+/)
    .filter(Boolean)
    .some((part) => part.toLowerCase() === token.toLowerCase());
}

function collapseWhitespace(value) {
  return value.replace(/\s+/g, " ").trim();
}

function decodeEntities(value) {
  return value
    .replaceAll("&amp;", "&")
    .replaceAll("&lt;", "<")
    .replaceAll("&gt;", ">")
    .replaceAll("&quot;", '"')
    .replaceAll("&#39;", "'")
    .replaceAll("&apos;", "'");
}

function isAbsoluteUrl(value) {
  return URL.canParse(value);
}

function normalizePage(url) {
  // canonicalizeUrl throws a TypeError for a value that is not a string, is blank or is only a fragment.
  if (typeof url !== "string" || url.trim() === "" || url.trim().startsWith("#")) {
    return String(url).trim();
  }
  return canonicalizeUrl(url);
}

/** The page URL from a URL string or a `{url}` descriptor, so both compare the same way. */
function pageAddress(page) {
  if (page && typeof page === "object" && typeof page.url === "string") {
    return page.url;
  }
  return page;
}

function groupKey(value) {
  return value.replace(/\s+/g, " ").trim().toLowerCase();
}

/**
 * Every non-blank content of the tags matching one identifying attribute, for example name="description".
 * @param {MetaHead} head
 * @param {"name"|"property"} attribute
 * @param {string} key
 * @returns {string[]}
 */
function tagContents(head, attribute, key) {
  const wanted = key.toLowerCase();
  return head.tags
    .filter((tag) => {
      const value = tag[attribute];
      return typeof value === "string" && value.toLowerCase() === wanted && tag.content.trim() !== "";
    })
    .map((tag) => tag.content);
}

function addToGroup(groups, key, url) {
  const urls = groups.get(key);
  if (urls) {
    urls.push(url);
  } else {
    groups.set(key, [url]);
  }
}

function addDuplicates(report, groups, code, label) {
  for (const urls of groups.values()) {
    if (urls.length < 2) {
      continue;
    }
    for (const url of urls) {
      report.add(new SeoFinding(code, SeoSeverity.Warning, `${label} is shared by ${urls.length} pages: ${urls.join(", ")}.`, url));
    }
  }
}

function isValidHreflang(value) {
  if (value.toLowerCase() === "x-default") {
    return true;
  }
  const parts = value.split("-");
  if (parts.length === 0 || parts.length > 3 || !/^[A-Za-z]{2,3}$/.test(parts[0])) {
    return false;
  }
  return parts.slice(1).every((part) => /^[A-Za-z]{4}$/.test(part) || /^[A-Za-z]{2}$/.test(part) || /^\d{3}$/.test(part));
}

function checkHreflang(report, pages, heads) {
  for (const page of pages) {
    const pageKey = normalizePage(page.url);
    const head = MetaHead.parse(page.html ?? "");
    for (const alternate of head.alternates) {
      if (alternate.hreflang.toLowerCase() === "x-default") {
        continue;
      }
      const targetKey = normalizePage(alternate.href);
      const target = heads.get(targetKey);
      if (!target || targetKey === pageKey) {
        continue;
      }
      const returns = target.alternates.some((link) => normalizePage(link.href) === pageKey);
      if (!returns) {
        report.add(new SeoFinding(
          "meta.hreflang.not-reciprocal",
          SeoSeverity.Warning,
          `hreflang ${alternate.hreflang} points at ${alternate.href}, which does not point back.`,
          page.url,
        ));
      }
    }
  }
}

function collectTitles(html) {
  const titles = [];
  const titlePattern = new RegExp(TITLE_PATTERN.source, "gi");
  let titleMatch;
  while ((titleMatch = titlePattern.exec(html)) !== null) {
    const text = collapseWhitespace(decodeEntities(titleMatch[1]));
    if (text !== "") {
      titles.push(text);
    }
  }
  return titles;
}

function parseLang(html) {
  const langMatch = HTML_LANG_PATTERN.exec(html);
  if (!langMatch) {
    return null;
  }
  const value = (langMatch[1] ?? langMatch[2] ?? "").trim();
  return value === "" ? null : value;
}

function processHeadTag(match, state) {
  const attributes = parseAttributes(match[2]);
  const tagName = match[1].toLowerCase();

  if (tagName === "meta") {
    handleMetaTag(attributes, state);
    return;
  }
  handleLinkTag(attributes, state);
}

function handleMetaTag(attributes, state) {
  const name = attributes.get("name") ?? null;
  const property = attributes.get("property") ?? null;
  const content = decodeEntities(attributes.get("content") ?? "");
  state.tags.push(new MetaTag(name, property, content));
  updateDescription(state, name, content);
  updateRobots(state, name, content);
}

function isDescriptionMeta(name) {
  return typeof name === "string" && name.toLowerCase() === "description";
}

function updateDescription(state, name, content) {
  if (!isDescriptionMeta(name)) {
    return;
  }
  if (state.description !== null) {
    return;
  }
  state.description = collapseWhitespace(content);
}

function isRobotsMeta(name) {
  return typeof name === "string" && name.toLowerCase() === "robots";
}

function updateRobots(state, name, content) {
  if (!isRobotsMeta(name)) {
    return;
  }
  if (state.robots !== null) {
    return;
  }
  state.robots = content.trim();
}

function handleLinkTag(attributes, state) {
  const rel = attributes.get("rel");
  const href = attributes.get("href");
  if (!rel || !href) {
    return;
  }
  if (hasToken(rel, "canonical")) {
    state.canonicals.push(decodeEntities(href).trim());
    return;
  }
  if (!hasToken(rel, "alternate")) {
    return;
  }
  const hreflang = attributes.get("hreflang");
  if (hreflang && hreflang.trim() !== "") {
    state.alternates.push(new HreflangLink(hreflang.trim(), decodeEntities(href).trim()));
  }
}
