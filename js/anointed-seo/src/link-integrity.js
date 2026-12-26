// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Fixed: xmlFailure cyclomatic 18-><=10, cognitive 28-><=15.

import { MetaHead } from "./meta.js";
import { SeoFinding, SeoSeverity } from "./severity.js";
import { isAbsoluteHttpUrl } from "./url.js";

/** How many child sitemaps of a sitemap index are read, at most. */
const MAX_CHILD_SITEMAPS = 5;

const REDIRECT_STATUSES = new Set([301, 302, 303, 307, 308]);
const LOC_PATTERN = /<loc\b[^>]*>([\s\S]*?)<\/loc>/i;

/**
 * The root element of a sitemap: "urlset", "sitemapindex", or null when the document declares neither.
 *
 * @param {string} xml
 * @returns {string|null}
 */
export function sitemapRoot(xml) {
  if (typeof xml !== "string") {
    return null;
  }
  const match = /<\s*(urlset|sitemapindex)\b/i.exec(xml);
  return match ? match[1].toLowerCase() : null;
}

function stripXmlNoise(xml) {
  return xml
    .replace(/<!--[\s\S]*?-->/g, "")
    .replace(/<!\[CDATA\[[\s\S]*?\]\]>/g, "")
    .replace(/<\?[\s\S]*?\?>/g, "")
    .replace(/<!DOCTYPE[^>]*>/gi, "");
}

function textOutsideRoot(text, open, stack) {
  const segment = text.slice(0, open === -1 ? text.length : open);
  return segment.trim() !== "" && stack.length === 0;
}

function parseTagName(tag, selfClosing) {
  const body = selfClosing ? tag.slice(0, -1) : tag;
  return body.split(/[\s>]/, 1)[0];
}

function closeTag(stack, tag) {
  const name = tag.slice(1).trim();
  if (stack.length === 0 || stack[stack.length - 1] !== name) {
    return { error: `the closing tag </${name}> has no open tag` };
  }
  stack.pop();
  return { error: null, rootClosed: stack.length === 0 };
}

function openTag(stack, rootClosed, tag) {
  const selfClosing = tag.endsWith("/");
  const name = parseTagName(tag, selfClosing);
  if (name === "") {
    return { error: "a tag has no name" };
  }
  if (stack.length === 0 && rootClosed) {
    return { error: "the document has more than one root element" };
  }
  if (!selfClosing) {
    stack.push(name);
    return { error: null, rootClosed: false };
  }
  return { error: null, rootClosed: stack.length === 0 ? true : rootClosed };
}

function scanXml(text) {
  const stack = [];
  let rootClosed = false;
  let index = 0;
  while (index < text.length) {
    const open = text.indexOf("<", index);
    if (textOutsideRoot(text.slice(index), open === -1 ? -1 : open - index, stack)) {
      return "text appears outside the root element";
    }
    if (open === -1) {
      break;
    }
    const close = text.indexOf(">", open);
    if (close === -1) {
      return "a tag is not closed";
    }
    const tag = text.slice(open + 1, close).trim();
    index = close + 1;
    const result = tag.startsWith("/") ? closeTag(stack, tag) : openTag(stack, rootClosed, tag);
    if (result.error) {
      return result.error;
    }
    rootClosed = result.rootClosed;
  }
  if (stack.length > 0) {
    return `the element <${stack[stack.length - 1]}> is not closed`;
  }
  if (!rootClosed) {
    return "the document has no root element";
  }
  return null;
}

/**
 * Why a document is not well-formed XML, or null when it is. Comments, CDATA sections, processing instructions and a
 * document type declaration are skipped, so a document is only called invalid when a tag is unclosed, a closing tag
 * has no open tag, or text sits outside the root element.
 *
 * @param {string} xml
 * @returns {string|null}
 */
export function xmlFailure(xml) {
  if (typeof xml !== "string") {
    return "the document has no root element";
  }
  return scanXml(stripXmlNoise(xml));
}

/**
 * The `<loc>` values of the `<url>` entries (or of the `<sitemap>` entries of an index), in document order.
 *
 * @param {string} xml
 * @param {"url"|"sitemap"} [element]
 * @returns {string[]}
 */
export function readLocs(xml, element = "url") {
  const locs = [];
  if (typeof xml !== "string") {
    return locs;
  }
  const entryPattern = new RegExp(`<${element}\\b[^>]*>([\\s\\S]*?)<\\/${element}>`, "gi");
  let entry;
  while ((entry = entryPattern.exec(xml)) !== null) {
    const loc = LOC_PATTERN.exec(entry[1]);
    if (!loc) {
      continue;
    }
    const value = decodeXml(loc[1]).trim();
    if (value !== "") {
      locs.push(value);
    }
  }
  return locs;
}

/**
 * A URL key for comparison: the fragment removed, the scheme and host lowercased, and the path, query and trailing
 * slash kept ordinal, so `/services` and `/services/` are different URLs.
 *
 * @param {string} value
 * @returns {string}
 */
export function normalizeUrl(value) {
  const url = new URL(value);
  url.hash = "";
  return url.href;
}

/** Validates the arguments of checkLinkIntegrity. */
function validateLinkIntegrityArgs(getOnceFn, settings, report) {
  if (typeof getOnceFn !== "function") {
    throw new TypeError("checkLinkIntegrity() needs a single hop fetch.");
  }
  if (!settings || typeof settings.fetchSitemap !== "function") {
    throw new TypeError("checkLinkIntegrity() needs a child sitemap fetch.");
  }
  if (typeof settings.isBlocked !== "function") {
    throw new TypeError("checkLinkIntegrity() needs a host guard.");
  }
  if (!report || typeof report.add !== "function") {
    throw new TypeError("checkLinkIntegrity() needs a report.");
  }
}

/** Returns the cached result of one fetch, fetching once per URL. */
function fetchOnceWithCache(cache, url, getOnceFn) {
  if (!cache.has(url)) {
    cache.set(url, getOnceFn(url));
  }
  return cache.get(url);
}

/** Runs the bounded worker pool that checks every URL in sitemap order. */
async function runLinkChecks(limit, urls, origin, settings, fetchOnce) {
  const results = new Array(limit);
  let next = 0;
  const worker = async () => {
    for (;;) {
      const index = next;
      next += 1;
      if (index >= limit) {
        return;
      }
      results[index] = await checkUrl(urls[index], origin, settings, fetchOnce);
    }
  };
  const workers = Array.from({ length: Math.min(settings.concurrency, limit) }, () => worker());
  await Promise.all(workers);
  return results;
}

/** Adds the findings of every checked URL in sitemap order, one cycle once. */
function addFindingsInOrder(results, report) {
  const seenLoops = new Set();
  for (const findings of results) {
    for (const pending of findings || []) {
      if (pending.loopKey) {
        if (seenLoops.has(pending.loopKey)) {
          continue;
        }
        seenLoops.add(pending.loopKey);
      }
      report.add(pending.finding);
    }
  }
}

/** Reports that the audit stopped at maxUrls. */
function addCappedFinding(report, urls, limit) {
  if (urls.length > limit) {
    report.add(
      new SeoFinding(
        "audit.links.capped",
        SeoSeverity.Info,
        `Checked ${limit} of ${urls.length} sitemap URLs; ${urls.length - limit} were skipped because maxUrls is ${limit}.`,
      ),
    );
  }
}

/**
 * Checks every sitemap URL and canonical target for status, redirects and redirect or canonical loops, then adds the
 * findings to the report in sitemap order, whatever order the requests finished in.
 *
 * @param {(url: string) => Promise<{
 *   statusCode: number|null,
 *   location: string|null,
 *   contentType: string|null,
 *   body: string|null,
 *   error: string|null,
 *   blocked: string|null,
 *   blockedReason: string|null,
 * }>} getOnceFn One request that does not follow a redirect.
 * @param {string} origin The audited origin; a URL on another host is reported and never requested.
 * @param {string} sitemapXml The sitemap body the audit already fetched.
 * @param {{
 *   maxUrls: number,
 *   concurrency: number,
 *   maxRedirects: number,
 *   fetchSitemap: (url: string) => Promise<{body: string|null, blockedReason: string|null, failure: string|null}>,
 *   isBlocked: (url: string) => Promise<{url: string, reason: string|null}|null>,
 * }} settings
 * @param {import("./severity.js").SeoReport} report
 * @returns {Promise<void>}
 */
export async function checkLinkIntegrity(getOnceFn, origin, sitemapXml, settings, report) {
  validateLinkIntegrityArgs(getOnceFn, settings, report);

  const urls = Array.isArray(settings.urls)
    ? settings.urls
    : await collectPageUrls(origin, sitemapXml, settings, report);
  if (urls.length === 0) {
    return;
  }
  const limit = Math.min(urls.length, settings.maxUrls);
  if (limit <= 0) {
    return;
  }

  // A per-run cache keyed by exact URL, so a URL is fetched at most once however many pages point at it.
  const cache = new Map();
  const fetchOnce = (url) => fetchOnceWithCache(cache, url, getOnceFn);

  // A bounded worker pool: each worker finishes one URL (and its redirect and canonical targets) before the next,
  // so the number of requests in flight never exceeds the configured concurrency, and results keep sitemap order.
  const results = await runLinkChecks(limit, urls, origin, settings, fetchOnce);

  addFindingsInOrder(results, report);

  addCappedFinding(report, urls, limit);
}

/** True when a child sitemap answer is a blocked refusal. */
function isBlockedChildAnswer(childAnswer) {
  return (
    childAnswer !== null &&
    childAnswer !== undefined &&
    childAnswer.blockedReason !== null &&
    childAnswer.blockedReason !== undefined
  );
}

/** True when a child sitemap answer has no readable body. */
function isUnreadableChildAnswer(childAnswer) {
  return (
    childAnswer === null ||
    childAnswer === undefined ||
    childAnswer.body === null ||
    childAnswer.body === undefined
  );
}

/** Processes one child sitemap of a sitemap index, reporting failures and adding its URLs. */
async function processChildSitemap(child, settings, report, urls, seen) {
  const childAnswer = await settings.fetchSitemap(child);
  if (isBlockedChildAnswer(childAnswer)) {
    report.add(blockedFinding(child, childAnswer.blockedReason));
    return;
  }
  if (isUnreadableChildAnswer(childAnswer)) {
    report.add(
      new SeoFinding(
        "sitemap.unreadable",
        SeoSeverity.Error,
        `The child sitemap ${child} of the sitemap index could not be read: ${(childAnswer && childAnswer.failure) ?? "the body was not read"}`,
        child,
      ),
    );
    return;
  }
  const failure = xmlFailure(childAnswer.body);
  if (failure !== null) {
    report.add(new SeoFinding("sitemap.invalid", SeoSeverity.Error, `The sitemap is not valid XML: ${failure}`, child));
    return;
  }
  if (sitemapRoot(childAnswer.body) !== "urlset") {
    return;
  }
  addUnique(readLocs(childAnswer.body), urls, seen);
}

/**
 * Reads the page URLs of a sitemap: a urlset's entries, or up to `MAX_CHILD_SITEMAPS` child sitemaps of a sitemap
 * index, in document order and without duplicates. A child sitemap that is refused, cannot be read or is malformed is
 * reported, so its URLs never vanish from the check without a trace.
 */
export async function collectPageUrls(origin, sitemapXml, settings, report) {
  const urls = [];
  const seen = new Set();
  const root = sitemapRoot(sitemapXml);
  if (root === "sitemapindex") {
    const children = readLocs(sitemapXml, "sitemap");
    let read = 0;
    for (const child of children) {
      if (read >= MAX_CHILD_SITEMAPS) {
        break;
      }
      if (!isAbsoluteHttpUrl(child)) {
        continue;
      }
      read += 1;
      await processChildSitemap(child, settings, report, urls, seen);
    }
    return urls;
  }
  if (root === "urlset") {
    addUnique(readLocs(sitemapXml), urls, seen);
  }
  return urls;
}

/** Checks one sitemap URL: its status, its redirect and its canonical target. */
async function checkUrl(url, origin, settings, fetchOnce) {
  const findings = [];
  if (!isAbsoluteHttpUrl(url)) {
    return findings;
  }
  // The guard runs before the host comparison, so a private or unresolvable target is a blocked refusal even when it
  // is on another host, and it is never requested either way.
  const blocked = await settings.isBlocked(url);
  if (blocked) {
    pushBlocked(findings, url, blocked.reason);
    return findings;
  }
  if (isForeignHost(url, origin)) {
    push(
      findings,
      new SeoFinding(
        "audit.sitemap-url.foreign-host",
        SeoSeverity.Warning,
        `The sitemap URL ${url} is on another host, so the audit did not fetch it.`,
        url,
      ),
    );
    return findings;
  }

  const answer = await fetchOnce(url);
  if (answer.blocked) {
    pushBlocked(findings, url, answer.blockedReason);
    return findings;
  }
  if (answer.error) {
    push(
      findings,
      new SeoFinding(
        "audit.sitemap-url.unreachable",
        SeoSeverity.Error,
        `The sitemap URL ${url} could not be fetched: ${answer.error}`,
        url,
      ),
    );
    return findings;
  }
  if (isRedirect(answer.statusCode)) {
    push(
      findings,
      new SeoFinding(
        "audit.sitemap-url.redirect",
        SeoSeverity.Warning,
        `The sitemap URL ${url} answered ${answer.statusCode} with a redirect to ${answer.location ?? ""}.`,
        url,
      ),
    );
    if (answer.location) {
      await followRedirect(url, answer.location, settings, fetchOnce, findings);
    }
    return findings;
  }
  if (answer.statusCode === 200) {
    await checkCanonical(url, answer, null, fetchOnce, findings);
    return findings;
  }
  // Any other 4xx or 5xx answer is reported with its status, so a broken URL names what the server said.
  push(
    findings,
    new SeoFinding("audit.sitemap-url.status", SeoSeverity.Error, `The sitemap URL ${url} answered ${answer.statusCode}.`, url),
  );
  return findings;
}

/**
 * Follows the redirect target one hop at a time, up to `maxRedirects`, looking for a page whose canonical resolves
 * back to the sitemap URL that started the chain.
 */
async function followRedirect(source, location, settings, fetchOnce, findings) {
  let current = location;
  const visited = new Set();
  const sourceKey = safeNormalize(source);
  if (sourceKey !== null) {
    visited.add(sourceKey);
  }
  for (let hop = 0; hop < Math.max(0, settings.maxRedirects); hop += 1) {
    const key = safeNormalize(current);
    if (key === null || visited.has(key)) {
      return;
    }
    visited.add(key);
    const answer = await fetchOnce(current);
    if (answer.blocked) {
      pushBlocked(findings, current, answer.blockedReason);
      return;
    }
    if (answer.error) {
      push(
        findings,
        new SeoFinding(
          "audit.sitemap-url.unreachable",
          SeoSeverity.Error,
          `The redirect target ${current} of the sitemap URL ${source} could not be fetched: ${answer.error}`,
          source,
        ),
      );
      return;
    }
    if (isRedirect(answer.statusCode)) {
      if (!answer.location) {
        return;
      }
      current = answer.location;
      continue;
    }
    if (answer.statusCode === 200) {
      await checkCanonical(current, answer, source, fetchOnce, findings);
    }
    return;
  }
}

/** Resolves a canonical value to its fetch target, or null when there is none. */
function canonicalFetchTarget(canonical, pageUrl) {
  if (canonical === null) {
    return null;
  }
  return resolveUrl(canonical, pageUrl);
}

/** True when the redirect source points back at the page through its canonical. */
function isRedirectCanonicalLoop(loopSource, targetKey) {
  if (loopSource === null) {
    return false;
  }
  const sourceKey = safeNormalize(loopSource);
  return sourceKey !== null && sourceKey === targetKey;
}

/** Reports a failed fetch of a canonical target; returns true when the caller should stop. */
function reportCanonicalFetchFailure(pageUrl, target, answer, findings) {
  if (answer.blocked) {
    pushBlocked(findings, target, answer.blockedReason);
    return true;
  }
  if (answer.error) {
    push(
      findings,
      new SeoFinding(
        "audit.canonical.status",
        SeoSeverity.Error,
        `The canonical target ${target} of ${pageUrl} could not be fetched: ${answer.error}`,
        pageUrl,
      ),
    );
    return true;
  }
  if (isRedirect(answer.statusCode)) {
    push(
      findings,
      new SeoFinding(
        "audit.canonical.redirect",
        SeoSeverity.Warning,
        `The canonical target ${target} of ${pageUrl} answered ${answer.statusCode} with a redirect.`,
        pageUrl,
      ),
    );
    return true;
  }
  if (answer.statusCode !== 200) {
    push(
      findings,
      new SeoFinding(
        "audit.canonical.status",
        SeoSeverity.Error,
        `The canonical target ${target} of ${pageUrl} answered ${answer.statusCode}.`,
        pageUrl,
      ),
    );
    return true;
  }
  return false;
}

/** Checks a fetched 200 page's canonical: its status, its redirect and a canonical loop. */
async function checkCanonical(pageUrl, page, loopSource, fetchOnce, findings) {
  const canonical = firstCanonical(page.body);
  const target = canonicalFetchTarget(canonical, pageUrl);
  if (target === null) {
    return;
  }
  const pageKey = safeNormalize(pageUrl);
  const targetKey = safeNormalize(target);
  if (pageKey === null || targetKey === null || pageKey === targetKey) {
    return;
  }

  if (isRedirectCanonicalLoop(loopSource, targetKey)) {
    pushLoop(
      findings,
      "rc",
      loopSource,
      target,
      new SeoFinding(
        "audit.redirect-canonical-loop",
        SeoSeverity.Error,
        `The sitemap URL ${loopSource} redirects to ${target}, whose canonical points back to ${loopSource}.`,
        loopSource,
      ),
    );
    return;
  }

  const answer = await fetchOnce(target);
  if (reportCanonicalFetchFailure(pageUrl, target, answer, findings)) {
    return;
  }

  const other = firstCanonical(answer.body);
  if (other === null) {
    return;
  }
  const otherTarget = resolveUrl(other, target);
  if (otherTarget !== null && safeNormalize(otherTarget) === pageKey) {
    pushLoop(
      findings,
      "cl",
      pageUrl,
      target,
      new SeoFinding(
        "audit.canonical.loop",
        SeoSeverity.Error,
        `The canonical targets ${pageUrl} and ${target} point at each other.`,
        pageUrl,
      ),
    );
  }
}

/** The shared blocked finding, so a refused target has one cause and one code. */
function blockedFinding(url, reason) {
  return new SeoFinding(
    "audit.fetch.blocked",
    SeoSeverity.Error,
    `The audit refused to fetch ${url} because it is not a public http or https address: ${reason ?? "the target is not public"}`,
    url,
  );
}

/** Adds the shared blocked finding to a page's findings. */
function pushBlocked(findings, url, reason) {
  push(findings, blockedFinding(url, reason));
}

/** Adds a finding with no cycle key. */
function push(findings, finding) {
  findings.push({ finding, loopKey: null });
}

/** Adds a loop finding with a key, so one cycle is reported once however many of its URLs are audited. */
function pushLoop(findings, prefix, first, second, finding) {
  const firstKey = safeNormalize(first) ?? first;
  const secondKey = safeNormalize(second) ?? second;
  const ordered = firstKey <= secondKey ? [firstKey, secondKey] : [secondKey, firstKey];
  findings.push({ finding, loopKey: `${prefix}|${ordered[0]}|${ordered[1]}` });
}

function firstCanonical(body) {
  return body === null || body === undefined ? null : MetaHead.parse(body).canonical;
}

/** Resolves a canonical value against its page URL, keeping only an absolute http or https answer. */
function resolveUrl(value, base) {
  if (typeof value !== "string" || value.trim() === "") {
    return null;
  }
  // A value that is not a URL cannot be a canonical target, so nothing is fetched.
  if (!URL.canParse(value, base)) {
    return null;
  }
  const resolved = new URL(value, base);
  return resolved.protocol === "http:" || resolved.protocol === "https:" ? resolved.href : null;
}

/** A normalized URL key, or null when the value is not an absolute URL. */
function safeNormalize(value) {
  // A value that is not a URL has no key to compare.
  return URL.canParse(value) ? normalizeUrl(value) : null;
}

/** True when a URL names a host other than the audited origin's. */
function isForeignHost(url, origin) {
  // An unparsable value is not a URL this step can request.
  if (!URL.canParse(url) || !URL.canParse(origin)) {
    return true;
  }
  return new URL(url).hostname.toLowerCase() !== new URL(origin).hostname.toLowerCase();
}

function isRedirect(statusCode) {
  return REDIRECT_STATUSES.has(statusCode);
}

function addUnique(source, target, seen) {
  for (const url of source) {
    // A relative or malformed loc is not a page URL to fetch.
    if (!isAbsoluteHttpUrl(url)) {
      continue;
    }
    if (!seen.has(url)) {
      seen.add(url);
      target.push(url);
    }
  }
}

function decodeXml(value) {
  return value
    .replaceAll("&lt;", "<")
    .replaceAll("&gt;", ">")
    .replaceAll("&quot;", '"')
    .replaceAll("&apos;", "'")
    .replaceAll("&#39;", "'")
    .replaceAll("&amp;", "&");
}
