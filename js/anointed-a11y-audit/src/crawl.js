// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The guarded fetcher and the crawler of the kit, one for one with the .NET crawler: an absolute http or https URL, a
 * host that is not loopback or private, at most one redirect on the same host, a byte cap, a timeout, robots.txt, a
 * same-host sitemap or page list, a page cap and one read per page, so two runs read the same pages in the same order.
 */

import { allFindings, evaluatePage, evaluateSite, failedByImpact } from "./engine.js";
import { A11yImpact, A11ySource, A11yStatus } from "./model.js";
import { CRAWLER_FINDING_IDS, crawlPlanned, crawlerFinding } from "./crawler.js";
import { parseHtml } from "./html.js";
import { logError, logWarning } from "./log.js";

/** The default page cap of one crawl. */
export const DEFAULT_MAX_PAGES = 50;

/** The largest page cap a crawl accepts, so a mistake cannot read a whole site. */
export const MAX_PAGE_CEILING = 500;

/** The default byte cap of one page. */
export const DEFAULT_MAX_BYTES = 2 * 1024 * 1024;

/** The default timeout of one read, in milliseconds. */
export const DEFAULT_TIMEOUT_MS = 10000;

/** The agent token the crawler names itself with. */
const AGENT_NAME = "anointed-a11y-audit";

const PAGE_EXTENSIONS = new Set(["html", "htm", "xhtml", "php", "asp"]);

/**
 * Tells whether a host is a loopback, private, link-local or unspecified address.
 * @param {string} host The host name or IP literal.
 * @returns {boolean} True when the crawler must not fetch it.
 */
export function isBlockedAddress(host) {
  if (typeof host !== "string" || host.trim() === "") {
    throw new TypeError("A host guard needs a host.");
  }

  const trimmed = host.trim().replace(/^\[|\]$/g, "").toLowerCase();
  if (trimmed === "localhost" || trimmed.endsWith(".localhost")) {
    return true;
  }

  if (/^\d{1,3}(\.\d{1,3}){3}$/.test(trimmed)) {
    const bytes = trimmed.split(".").map(Number);
    if (bytes.some((byte) => byte > 255)) {
      return false;
    }
    if (bytes[0] === 0 || bytes[0] === 10 || bytes[0] === 127) {
      return true;
    }
    if (bytes[0] === 169 && bytes[1] === 254) {
      return true;
    }
    if (bytes[0] === 172 && bytes[1] >= 16 && bytes[1] <= 31) {
      return true;
    }
    if (bytes[0] === 192 && bytes[1] === 168) {
      return true;
    }
    if (bytes[0] === 100 && bytes[1] >= 64 && bytes[1] <= 127) {
      return true;
    }
    return false;
  }

  if (trimmed.includes(":")) {
    return trimmed === "::1" || trimmed === "::" || /^f[cd][0-9a-f]{2}:/.test(trimmed) || /^fe[89ab][0-9a-f]:/.test(trimmed);
  }

  return false;
}

/**
 * Normalizes a URL, so two spellings of one page fetch once.
 * @param {string} url The absolute URL.
 * @returns {string} The normalized URL.
 */
export function normalizeUrl(url) {
  if (typeof url !== "string" || url.trim() === "") {
    throw new TypeError("A URL is needed.");
  }
  const parsed = new URL(url.trim());
  if (parsed.protocol !== "http:" && parsed.protocol !== "https:") {
    throw new TypeError(`The URL '${url}' is not http or https.`);
  }
  parsed.hash = "";
  return parsed.href;
}

/**
 * Resolves a link found in a page against the page URL.
 * @param {string} baseUrl The absolute URL of the page that holds the link.
 * @param {string} href The href value, which may be relative.
 * @returns {string|null} The normalized absolute URL, or null when the crawler may not fetch it.
 */
export function resolveLink(baseUrl, href) {
  let base;
  let target;
  try {
    base = new URL(baseUrl);
    target = new URL(href.trim(), base);
  } catch (error) {
    logWarning("crawl.resolveLink", `The link '${href}' on ${baseUrl} is not a URL, so the crawler skipped it.`, error);
    return null;
  }
  if (target.protocol !== "http:" && target.protocol !== "https:") {
    return null;
  }
  if (isBlockedAddress(target.hostname)) {
    return null;
  }
  if (target.hostname.toLowerCase() !== base.hostname.toLowerCase()) {
    return null;
  }
  const last = target.pathname.slice(target.pathname.lastIndexOf("/") + 1);
  const dot = last.lastIndexOf(".");
  if (dot > 0 && !PAGE_EXTENSIONS.has(last.slice(dot + 1).toLowerCase())) {
    return null;
  }
  return normalizeUrl(target.href);
}

/**
 * Reads one answer with the browser's fetch, and never follows a redirect itself, so the guard sees every hop.
 * @param {string} url The absolute URL.
 * @param {{maxBytes: number, timeoutMs: number}} limits The byte cap and the timeout.
 * @returns {Promise<{statusCode: number, contentType: string|null, body: Buffer, location: string|null}>} The answer.
 */
async function readOverHttp(url, limits) {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), limits.timeoutMs);
  try {
    const response = await fetch(url, {
      redirect: "manual",
      signal: controller.signal,
      headers: { "user-agent": limits.userAgent },
    });
    const buffer = Buffer.from(await response.arrayBuffer());
    return {
      statusCode: response.status,
      contentType: response.headers.get("content-type"),
      body: buffer.subarray(0, limits.maxBytes),
      location: response.headers.get("location"),
    };
  } finally {
    clearTimeout(timer);
  }
}

/**
 * Checks the answer of the transport, so a broken transport fails fast instead of reading as a clean page.
 * @param {object} answer The answer to check.
 * @param {string} url The URL the transport answered.
 * @returns {void}
 * @throws {TypeError} The answer carries no status code, no content type, no body or no location.
 */
function validateAnswer(answer, url) {
  const problems = [];
  if (answer === null || typeof answer !== "object") {
    problems.push("it is not an object");
  } else {
    if (!Number.isInteger(answer.statusCode)) {
      problems.push("statusCode is not a whole number");
    }
    if (answer.contentType !== null && typeof answer.contentType !== "string") {
      problems.push("contentType is not a string or null");
    }
    if (!Buffer.isBuffer(answer.body)) {
      problems.push("body is not a Buffer");
    }
    if (answer.location !== null && typeof answer.location !== "string") {
      problems.push("location is not a string or null");
    }
  }
  if (problems.length > 0) {
    throw new TypeError(`The transport answered '${url}' with a malformed answer: ${problems.join("; ")}.`);
  }
}

/**
 * Builds the guarded fetcher: it refuses a loopback or private host, follows one same-host redirect, caps the body and
 * turns a failure into a typed result instead of a throw.
 * @param {{read?: Function, maxBytes?: number, timeoutMs?: number}} [options] The transport and the limits.
 * @returns {(url: string) => Promise<{url: string, finalUrl: string|null, statusCode: number|null, contentType: string|null, body: string, bytesRead: number, truncated: boolean, failure: string|null}>} The fetcher.
 */
export function createGuardedFetch(options = {}) {
  const limits = {
    maxBytes: options.maxBytes ?? DEFAULT_MAX_BYTES,
    timeoutMs: options.timeoutMs ?? DEFAULT_TIMEOUT_MS,
    userAgent: options.userAgent ?? `${AGENT_NAME}/1.0 (+https://github.com/AnointedAutomation/AnointedAutomation)`,
    maxRedirects: options.maxRedirects ?? 1,
  };
  const allowPrivateHosts = options.allowPrivateHosts === true;
  const resolveHost = options.resolveHost ?? null;
  const read = options.read ?? ((url, caps) => readOverHttp(url, caps));

  return async function fetchOne(url) {
    const normalized = normalizeUrl(url);
    let start;
    try {
      start = new URL(normalized);
    } catch (error) {
      logError("crawl.createGuardedFetch", `The URL '${url}' is not an absolute URL, so the read cannot start.`, error);
      throw new TypeError(`The URL '${url}' is not an absolute URL.`);
    }
    if (!allowPrivateHosts && isBlockedAddress(start.hostname)) {
      return failed(normalized, `The host ${start.hostname} is a loopback or private address, so the crawler will not read it.`);
    }
    const refused = await resolveRefused(normalized, resolveHost, allowPrivateHosts);
    if (refused !== null) {
      return failed(normalized, refused);
    }

    let answer;
    try {
      answer = await read(normalized, limits);
    } catch (error) {
      logWarning("crawl.createGuardedFetch", `The request for ${normalized} failed, so the page is a typed failure.`, error);
      return failed(normalized, `The request failed: ${error.message}`);
    }
    validateAnswer(answer, normalized);

    let finalUrl = normalized;
    let hops = 0;
    while ([301, 302, 303, 307, 308].includes(answer.statusCode)) {
      if (hops >= limits.maxRedirects) {
        return failed(normalized, `The page redirected more than ${limits.maxRedirects} times, so the crawler stopped.`);
      }
      if (answer.location === null || answer.location === undefined) {
        return failed(normalized, `The page redirected (HTTP ${answer.statusCode}) without a Location header.`);
      }
      let target;
      try {
        target = new URL(answer.location, start);
      } catch (error) {
        logWarning("crawl.createGuardedFetch", `The redirect target '${answer.location}' of ${normalized} is not a URL, so the crawler stopped.`, error);
        return failed(normalized, `The redirect target '${answer.location}' is not a URL.`);
      }
      if (!allowPrivateHosts && isBlockedAddress(target.hostname)) {
        return failed(normalized, `The redirect goes to the loopback or private host ${target.hostname}, so the crawler stopped.`);
      }
      if (target.hostname.toLowerCase() !== start.hostname.toLowerCase()) {
        return failed(normalized, `The redirect leaves ${start.hostname} for ${target.hostname}, so the crawler stopped after one hop.`);
      }
      try {
        answer = await read(target.href, limits);
      } catch (error) {
        logWarning("crawl.createGuardedFetch", `The redirect target ${target.href} of ${normalized} failed, so the page is a typed failure.`, error);
        return failed(normalized, `The redirect target failed: ${error.message}`);
      }
      validateAnswer(answer, target.href);
      finalUrl = normalizeUrl(target.href);
      hops += 1;
    }

    const body = answer.body;
    const truncated = body.length > limits.maxBytes;
    const bytes = truncated ? body.subarray(0, limits.maxBytes) : body;
    return {
      url: finalUrl,
      finalUrl,
      statusCode: answer.statusCode,
      contentType: answer.contentType,
      body: bytes.toString("utf8"),
      bytesRead: bytes.length,
      truncated,
      failure: answer.statusCode >= 200 && answer.statusCode <= 299 ? null : `The page answered HTTP ${answer.statusCode}.`,
    };
  };
}

/**
 * Asks the caller's resolver whether a URL's host is a private address, and returns why it is refused, or null when the
 * read may go ahead. A resolver that throws refuses the page, so a lookup failure cannot open a hole in the guard.
 * @param {string} url The URL about to be read.
 * @param {Function|null} resolveHost The resolver, or null to skip the lookup.
 * @param {boolean} allowPrivateHosts True when the caller allowed a private host.
 * @returns {Promise<string|null>} Why the page is refused, or null.
 */
async function resolveRefused(url, resolveHost, allowPrivateHosts) {
  if (resolveHost === null || allowPrivateHosts) {
    return null;
  }

  let addresses;
  try {
    addresses = await resolveHost(url);
  } catch (error) {
    logWarning("crawl.createGuardedFetch", `The host of ${url} could not be resolved, so the page is a typed failure.`, error);
    return `The host of ${url} could not be resolved, so the crawler will not read it.`;
  }
  if (!Array.isArray(addresses)) {
    return null;
  }

  for (const address of addresses) {
    if (isBlockedAddress(String(address))) {
      return `The host of ${url} resolves to the private address ${address}, so the crawler will not read it.`;
    }
  }

  return null;
}

/** A typed failure with no answer. */
function failed(url, failure) {
  return { url, finalUrl: null, statusCode: null, contentType: null, body: "", bytesRead: 0, truncated: false, failure };
}

/**
 * Tells whether a fetch result carries an HTML page.
 * @param {object} page The fetch result.
 * @returns {boolean} True for a text/html or application/xhtml+xml answer, or an HTML body when no type is given.
 */
export function isHtmlPage(page) {
  if (page.failure !== null || page.statusCode === null || page.statusCode < 200 || page.statusCode > 299) {
    return false;
  }
  if (typeof page.contentType === "string" && page.contentType.length > 0) {
    const type = page.contentType.toLowerCase();
    return type.includes("html") || type.includes("xml");
  }
  return page.body.trimStart().startsWith("<");
}

/** Parses the robots.txt rules of the * group and our own group. */
function parseRobots(text) {
  const rules = [];
  let applies = false;
  let inAgentBlock = false;
  let lastLineWasAgent = false;

  for (const raw of text.replaceAll("\r\n", "\n").split("\n")) {
    const line = raw.split("#")[0].trim();
    if (line === "") {
      continue;
    }
    const colon = line.indexOf(":");
    if (colon <= 0) {
      continue;
    }
    const key = line.slice(0, colon).trim().toLowerCase();
    const value = line.slice(colon + 1).trim();

    if (key === "user-agent") {
      if (!lastLineWasAgent) {
        applies = false;
      }
      applies = applies || value === "*" || value.toLowerCase().includes(AGENT_NAME);
      inAgentBlock = true;
      lastLineWasAgent = true;
      continue;
    }

    lastLineWasAgent = false;
    if (!inAgentBlock || !applies) {
      continue;
    }
    if (key === "disallow" && value.length > 0) {
      rules.push({ allow: false, path: value });
    } else if (key === "allow" && value.length > 0) {
      rules.push({ allow: true, path: value });
    }
  }

  return (pathAndQuery) => {
    let best = -1;
    let allowed = true;
    for (const rule of rules) {
      if (!pathAndQuery.startsWith(rule.path)) {
        continue;
      }
      if (rule.path.length > best) {
        best = rule.path.length;
        allowed = rule.allow;
      }
    }
    return allowed;
  };
}

/**
 * Crawls one site: the start page, the pages the caller names, the same-host pages of the sitemap and every same-host
 * link in document order, breadth first, up to the page cap.
 * @param {string} startUrl The absolute http or https URL to start from.
 * @param {{maxPages?: number, respectRobots?: boolean, useSitemap?: boolean, pageUrls?: string[], fetcher?: Function}} [options] How far to crawl.
 * @returns {Promise<{pages: object[], pagesSkippedByCap: number, pagesSkippedByRobots: number}>} The pages and the skip counts.
 */
export async function crawlSite(startUrl, options = {}) {
  const maxPages = options.maxPages ?? DEFAULT_MAX_PAGES;
  if (!Number.isInteger(maxPages) || maxPages < 1 || maxPages > MAX_PAGE_CEILING) {
    throw new TypeError(`The page cap must be between 1 and ${MAX_PAGE_CEILING}.`);
  }

  const fetchOne = options.fetcher ?? createGuardedFetch();
  const start = normalizeUrl(startUrl);
  const startUri = new URL(start);
  const origin = startUri.origin;

  const queue = [start];
  const queued = new Set(queue);

  const enqueue = (url) => {
    if (!queued.has(url)) {
      queued.add(url);
      queue.push(url);
    }
  };

  const pageUrls = options.pageUrls === undefined ? [] : options.pageUrls;
  if (!Array.isArray(pageUrls) || pageUrls.some((named) => typeof named !== "string" || named.trim() === "")) {
    throw new TypeError("The pages to audit are a list of URLs, and each one is a non-empty string.");
  }

  for (const named of pageUrls) {
    const resolved = resolveLink(start, named) ?? (/^https?:\/\//i.test(named) ? normalizeUrl(named) : null);
    if (resolved !== null) {
      enqueue(resolved);
    }
  }

  if (options.useSitemap === true || options.useSitemap === undefined) {
    const sitemap = await fetchOne(`${origin}/sitemap.xml`);
    if (sitemap.failure === null) {
      const matches = sitemap.body.matchAll(/<loc>([^<]+)<\/loc>/gi);
      for (const match of matches) {
        const loc = match[1].trim();
        try {
          const uri = new URL(loc);
          if (uri.hostname.toLowerCase() !== startUri.hostname.toLowerCase() || isBlockedAddress(uri.hostname)) {
            continue;
          }
          enqueue(normalizeUrl(loc));
        } catch (error) {
          logWarning("crawl.crawlSite", `The sitemap entry '${loc}' of ${start} is not a usable URL, so the crawl left it out.`, error);
          continue;
        }
      }
    }
  }

  let isAllowed = () => true;
  if (options.respectRobots !== false) {
    const robots = await fetchOne(`${origin}/robots.txt`);
    if (robots.failure === null && robots.body.length > 0) {
      isAllowed = parseRobots(robots.body);
    }
  }

  const pages = [];
  const visited = new Set();
  let pagesSkippedByCap = 0;
  let pagesSkippedByRobots = 0;

  while (queue.length > 0) {
    const url = queue.shift();
    if (visited.has(url)) {
      continue;
    }
    visited.add(url);

    const uri = new URL(url);
    if (!isAllowed(`${uri.pathname}${uri.search}`)) {
      pagesSkippedByRobots++;
      continue;
    }
    if (pages.length >= maxPages) {
      pagesSkippedByCap = queue.length + 1;
      break;
    }

    const page = await fetchOne(url);
    pages.push(page);
    if (!isHtmlPage(page) || page.body.length === 0) {
      continue;
    }

    const document = parseHtml(page.body);
    for (const element of document.allElements) {
      if (element.tagName !== "a") {
        continue;
      }
      const href = element.getAttribute("href");
      if (href === null) {
        continue;
      }
      const link = resolveLink(url, href);
      if (link !== null) {
        enqueue(link);
      }
    }
  }

  return { pages, pagesSkippedByCap, pagesSkippedByRobots };
}

/**
 * Runs a whole site audit: crawl, then the page rules on every page, the site rules over the site and one result.
 *
 * When `sourceKind` is set, the pages come only from that source: `"sitemap"` reads `sitemapUrl` and `"list"` reads
 * `urls`, each in order, with the page cap, robots.txt, the same-host rule and the concurrency of the .NET
 * A11yCrawler. Without `sourceKind` the crawl reads the start page, the listed pages, the sitemap and then follows
 * same-host links, as it always did.
 * @param {string} startUrl The absolute http or https URL to start from.
 * @param {object} [options] The crawl and the import.
 * @returns {Promise<object>} The site result, in the shape the report writes.
 */
export async function auditSite(startUrl, options = {}) {
  const crawl = options.sourceKind === undefined
    ? await crawlSite(startUrl, options)
    : await crawlPlanned(startUrl, options);
  const imported = options.importedFindings === undefined ? [] : options.importedFindings;
  if (!Array.isArray(imported)) {
    throw new TypeError("The imported findings are a list of findings.");
  }

  const results = [];
  const parsedForSite = [];
  const siteFindings = crawl.siteFindings === undefined ? [] : [...crawl.siteFindings];

  for (const page of crawl.pages) {
    if (page.failure !== null) {
      siteFindings.push(crawlerFinding(
        CRAWLER_FINDING_IDS.PageFailed,
        A11yStatus.Failed,
        A11yImpact.Serious,
        page.url,
        `The page could not be read: ${page.failure}`,
      ));
      results.push(pageResult(page, [], page.failure));
      continue;
    }

    if (!isHtmlPage(page)) {
      siteFindings.push(crawlerFinding(
        CRAWLER_FINDING_IDS.PageNotHtml,
        A11yStatus.NeedsReview,
        A11yImpact.Minor,
        page.url,
        "The page is not HTML, so the rules left it out. Check the file yourself.",
      ));
      results.push(pageResult(page, [], "The page is not HTML, so no rule could read it."));
      continue;
    }

    const context = { pageUrl: page.finalUrl === null ? page.url : page.finalUrl, truncated: page.truncated };
    let findings = evaluatePage(page.body, context);
    const forPage = imported.filter((finding) => finding.pageUrl === context.pageUrl || finding.pageUrl === page.url);
    if (forPage.length > 0) {
      const { mergeFindings } = await import("./axe.js");
      findings = mergeFindings(findings, forPage);
    }

    results.push(pageResult(page, findings, null));
    parsedForSite.push({ context, html: page.body });

    if (page.truncated) {
      siteFindings.push(crawlerFinding(
        CRAWLER_FINDING_IDS.PageTruncated,
        A11yStatus.NeedsReview,
        A11yImpact.Moderate,
        context.pageUrl,
        "The page was longer than the byte cap, so the rules read only its first part. Raise the byte cap to check the rest, or expect problems past the cut.",
      ));
    }
  }

  if (parsedForSite.length > 0) {
    siteFindings.push(...evaluateSite(parsedForSite));
  }

  const all = [...results.flatMap((page) => page.findings), ...siteFindings];
  const site = {
    siteUrl: startUrl,
    pagesAudited: results.length,
    pagesFailed: results.filter((page) => page.failure !== null).length,
    pagesSkippedByCap: crawl.pagesSkippedByCap,
    pagesSkippedByRobots: crawl.pagesSkippedByRobots,
    needsReviewCount: all.filter((finding) => finding.status === A11yStatus.NeedsReview).length,
    failedByImpact: failedByImpact(all),
    pages: results,
    siteFindings,
  };
  site.topRules = topRules(site);
  site.worstPages = worstPages(site);
  return site;
}

/**
 * Builds one page result in the shape the report writes.
 * @param {object} page The fetch result.
 * @param {object[]} findings The findings of the page.
 * @param {string|null} failure Why the page could not be read, or null.
 * @returns {object} The page result.
 */
function pageResult(page, findings, failure) {
  return {
    url: page.url,
    finalUrl: page.finalUrl,
    statusCode: page.statusCode,
    contentType: page.contentType,
    bytesRead: page.bytesRead,
    truncated: page.truncated,
    failure,
    findings,
  };
}

/**
 * Counts the failed findings of every rule, most places first and then rule id.
 * @param {object} site The site result.
 * @returns {{ruleId: string, count: number}[]} Up to ten rules.
 */
function topRules(site) {
  const counts = new Map();
  for (const finding of allFindings(site)) {
    if (finding.status !== A11yStatus.Failed) {
      continue;
    }
    counts.set(finding.ruleId, (counts.get(finding.ruleId) ?? 0) + 1);
  }

  return [...counts.entries()]
    .map(([ruleId, count]) => ({ ruleId, count }))
    .sort((left, right) => (right.count - left.count)
      || (left.ruleId < right.ruleId ? -1 : left.ruleId > right.ruleId ? 1 : 0))
    .slice(0, 10);
}

/**
 * Counts the failed findings of every page, most problems first and then URL. A page with no failed finding is left out.
 * @param {object} site The site result.
 * @returns {{url: string, count: number}[]} Up to ten pages.
 */
function worstPages(site) {
  return site.pages
    .map((page) => ({ url: page.url, count: page.findings.filter((finding) => finding.status === A11yStatus.Failed).length }))
    .filter((page) => page.count > 0)
    .sort((left, right) => (right.count - left.count) || (left.url < right.url ? -1 : left.url > right.url ? 1 : 0))
    .slice(0, 10);
}
